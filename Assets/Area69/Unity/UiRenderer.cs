using System;
using System.Collections.Generic;
using Area69.Art;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Area69.Unity
{
    /// <summary>
    /// Renders a VNode tree into UI Toolkit VisualElements and keeps it up to date with a keyed diff:
    /// elements are created once, patched in place, moved when their order changes and removed when
    /// their node disappears. The tree is never rebuilt wholesale.
    ///
    /// One <see cref="Rec"/> per element remembers what was last applied (resolved style, text, draw
    /// key...) so a patch only touches what changed. Click handlers are looked up through the record
    /// at click time, so the fresh closures of every render are used without re-registering anything.
    ///
    /// Picking: only interactive nodes (anything with onClick, Buttons, Scroll, Input) take part in
    /// picking; everything else is PickingMode.Ignore so decorative overlays never swallow taps.
    /// </summary>
    public sealed class UiRenderer
    {
        const float DisabledOpacity = 0.45f;
        const float PressScale = 0.04f;        // pressed = 0.96
        const float PressTint = 0.16f;

        sealed class Rec
        {
            public NodeKind kind;
            public string key, id, cls;
            public VNode node;
            public VisualElement el;            // the node's element
            public VisualElement host;          // where its children live (ScrollView content container, else el)
            public Rec parent;
            public List<Rec> kids, spare;
            public bool dead, isRoot;

            public Style applied;               // last resolved style (our own copy)
            public bool hadInline;
            public int themeVersion = -1;

            public string text;                 // Text / Input
            public string drawKey;              // Art
            public bool animated, inAnimatedArt;
            public Label placeholder;           // Input
            public VisualElement inputInner;    // Input
            public string placeholderText;
            public bool horizontal;             // Scroll

            public Clickable clickable;
            public bool pressed, disabled;
            public float press;                 // 0..1 eased press amount

            public int animKind, enterKind;
            public float phase, enterT;
            public bool inTweens;

            // what is currently written to the element (identity for a fresh element)
            public float wOpacity = 1f, wScale = 1f, wRot, wTx, wTy;
            public Col? wBg;
        }

        readonly VisualElement mount;
        readonly Action<string> playSfx;
        readonly ChildMatcher matcher = new ChildMatcher();
        readonly List<Rec> tweens = new List<Rec>();
        readonly List<Rec> animatedArt = new List<Rec>();
        readonly Dictionary<string, Vector2> scrollMemory = new Dictionary<string, Vector2>();

        Rec root;
        float clock;
        int serial;
        bool reducedMotion;
        Rec lastClicked;
        int lastClickFrame = -1;
        int artErrors;

        static readonly Func<Rec, int> RecKind = r => (int)r.kind;
        static readonly Func<Rec, string> RecKey = r => r.key;
        static readonly Func<VNode, int> NodeKindOf = n => (int)n.kind;
        static readonly Func<VNode, string> NodeKey = n => n.key;

        /// <summary>Seconds passed to animated art (the app's clock).</summary>
        public float ArtTime;

        /// <summary>Number of live elements (diagnostics).</summary>
        public int ElementCount { get; private set; }

        /// <param name="mount">Element the root node is added to; it receives the inherited text defaults.</param>
        /// <param name="playSfx">Called with a sound id when a pressable node is clicked (may be null).</param>
        public UiRenderer(VisualElement mount, Action<string> playSfx)
        {
            this.mount = mount;
            this.playSfx = playSfx;
            StyleApplier.ApplyRootTextDefaults(mount);
            mount.pickingMode = PickingMode.Ignore;
        }

        /// <summary>Skips anim / enter animations and the press scale (settings.reducedMotion).</summary>
        public bool ReducedMotion
        {
            get { return reducedMotion; }
            set
            {
                if (reducedMotion == value) return;
                reducedMotion = value;
                if (root != null) Rewrite(root);
            }
        }

        // ================================================================== public surface

        /// <summary>Shows a new tree, re-using everything that can be re-used from the previous one.</summary>
        public void Show(VNode tree)
        {
            if (tree == null) { Clear(); return; }
            if (root != null && root.kind == tree.kind && root.key == tree.key)
            {
                Patch(root, tree);
                return;
            }
            if (root != null) { Dispose(root); root.el.RemoveFromHierarchy(); root = null; }
            root = Create(tree, null, true);
            mount.Add(root.el);
        }

        public void Clear()
        {
            if (root == null) return;
            Dispose(root);
            root.el.RemoveFromHierarchy();
            root = null;
        }

        /// <summary>Advances host animations. Call once per frame with the unscaled frame time.</summary>
        public void Tick(float dt)
        {
            if (!(dt > 0f)) dt = 0f;
            if (dt > 0.1f) dt = 0.1f;
            clock += dt;

            for (int i = animatedArt.Count - 1; i >= 0; i--)
            {
                Rec r = animatedArt[i];
                if (r.dead || !r.animated)
                {
                    r.inAnimatedArt = false;
                    animatedArt[i] = animatedArt[animatedArt.Count - 1];
                    animatedArt.RemoveAt(animatedArt.Count - 1);
                    continue;
                }
                r.el.MarkDirtyRepaint();
            }

            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                Rec r = tweens[i];
                if (!r.dead && Step(r, dt)) continue;
                r.inTweens = false;
                tweens[i] = tweens[tweens.Count - 1];
                tweens.RemoveAt(tweens.Count - 1);
            }
        }

        /// <summary>Panel-space rectangle of the node with this id, if it is on screen (tutorial pointers, tests).</summary>
        public bool TryGetRect(string id, out Rect rect)
        {
            rect = default(Rect);
            if (string.IsNullOrEmpty(id) || root == null) return false;
            VisualElement e = null;
            try { e = mount.Q(id, (string)null); } catch (Exception) { }
            if (e == null) return false;
            rect = e.worldBound;
            return !float.IsNaN(rect.width) && rect.width > 0f;
        }

        // ================================================================== create / patch / dispose

        Rec Create(VNode n, Rec parent, bool isRoot)
        {
            var r = new Rec { kind = n.kind, key = n.key, node = n, parent = parent, isRoot = isRoot };
            serial++;
            r.phase = TweenMath.PhaseOf(n.key ?? n.id, serial);

            switch (n.kind)
            {
                case NodeKind.Text:
                    {
                        var label = new Label();
                        label.ClearClassList();              // no theme margins/padding: the VNode style is the whole truth
                        label.enableRichText = true;
                        r.el = r.host = label;
                        break;
                    }
                case NodeKind.Scroll:
                    {
                        Style peek = UiTheme.Resolve(n);
                        r.horizontal = peek.dir == Dir.Row;
                        var sv = new ScrollView(r.horizontal ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical);
                        sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                        sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                        sv.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
                        sv.mouseWheelScrollSize = 120f;
                        r.el = sv;
                        r.host = sv.contentContainer;
                        // content fills the viewport when short (so justify/align behave) and overflows when long
                        r.host.style.flexGrow = 1f;
                        r.host.style.flexShrink = 0f;
                        RestoreScroll(r, sv);
                        break;
                    }
                case NodeKind.Input:
                    r.el = CreateInput(r);
                    r.host = null;                           // inputs have no VNode children
                    break;
                case NodeKind.Art:
                    r.el = r.host = new ArtElement(this);
                    break;
                default:
                    r.el = r.host = new VisualElement();
                    break;
            }
            r.el.userData = r;
            ElementCount++;

            // dynamic-transform hint only at creation: changing usage hints on an attached element is not worth the risk
            if (!reducedMotion && TweenMath.LoopKind(n.anim) != TweenMath.None)
            {
                try { r.el.usageHints = UsageHints.DynamicTransform; } catch (Exception) { }
            }

            ApplyNode(r, n, true);

            if (r.host != null && n.kids != null && n.kids.Count > 0)
            {
                r.kids = new List<Rec>(n.kids.Count);
                for (int i = 0; i < n.kids.Count; i++)
                {
                    VNode c = n.kids[i];
                    if (c == null) continue;
                    Rec cr = Create(c, r, false);
                    r.kids.Add(cr);
                    r.host.Add(cr.el);
                }
            }

            // entrance: only for nodes that are new on screen
            int enter = reducedMotion ? TweenMath.None : TweenMath.EnterKind(n.enter);
            if (enter != TweenMath.None)
            {
                r.enterKind = enter;
                r.enterT = 0f;
                WriteComposite(r);                           // start pose now, so there is no one-frame flash
                AddTween(r);
            }
            return r;
        }

        void Patch(Rec r, VNode n)
        {
            r.node = n;
            ApplyNode(r, n, false);
            if (r.host != null) DiffKids(r, n.kids);
        }

        void ApplyNode(Rec r, VNode n, bool first)
        {
            // ---- style (skip entirely when it cannot have changed: same classes, no inline style, same theme)
            bool unchanged = !first && !r.hadInline && n.style == null && r.themeVersion == UiTheme.Version && string.Equals(r.cls, n.cls);
            bool styleChanged = false;
            if (!unchanged)
            {
                Style s = UiTheme.Resolve(n);
                float defaultGrow = r.isRoot && !s.h.HasValue && !s.hPct.HasValue && s.absolute != true ? 1f : 0f;
                StyleApplier.Apply(r.el, r.host ?? r.el, s, first || r.isRoot ? null : r.applied, defaultGrow);
                r.applied = s;
                r.cls = n.cls;
                r.hadInline = n.style != null;
                r.themeVersion = UiTheme.Version;
                styleChanged = true;
            }

            if (first || !string.Equals(r.id, n.id))
            {
                r.id = n.id;
                r.el.name = n.id ?? "";
            }

            // ---- kind specifics
            switch (r.kind)
            {
                case NodeKind.Text:
                    {
                        string t = n.text ?? "";
                        if (first || !string.Equals(r.text, t)) { r.text = t; ((Label)r.el).text = t; }
                        break;
                    }
                case NodeKind.Input:
                    PatchInput(r, n, first, styleChanged);
                    break;
                case NodeKind.Scroll:
                    {
                        bool horizontal = r.applied.dir == Dir.Row;
                        if (horizontal != r.horizontal)
                        {
                            r.horizontal = horizontal;
                            ((ScrollView)r.el).mode = horizontal ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical;
                        }
                        break;
                    }
                case NodeKind.Art:
                    {
                        var art = (ArtElement)r.el;
                        art.draw = n.draw;                   // always the newest closure
                        bool repaint = first || n.drawKey == null || !string.Equals(n.drawKey, r.drawKey);
                        r.drawKey = n.drawKey;
                        r.animated = n.animated;
                        if (r.animated && !r.inAnimatedArt) { r.inAnimatedArt = true; animatedArt.Add(r); }
                        if (repaint) art.MarkDirtyRepaint();
                        break;
                    }
            }

            // ---- interaction
            bool wantsClick = n.onClick != null || r.kind == NodeKind.Button;
            if (wantsClick && r.clickable == null) AttachClick(r);
            bool interactive = wantsClick || r.kind == NodeKind.Scroll || r.kind == NodeKind.Input;
            PickingMode pm = interactive ? PickingMode.Position : PickingMode.Ignore;
            if (r.el.pickingMode != pm) r.el.pickingMode = pm;
            if (!wantsClick && r.pressed) r.pressed = false;

            // ---- animation + composite (opacity / background / transform)
            int loop = TweenMath.LoopKind(n.anim);
            bool compositeDirty = styleChanged || first;
            if (loop != r.animKind) { r.animKind = loop; compositeDirty = true; }
            if (n.disabled != r.disabled) { r.disabled = n.disabled; compositeDirty = true; }
            if (compositeDirty) WriteComposite(r);
            if (r.animKind != TweenMath.None && !reducedMotion) AddTween(r);
        }

        void DiffKids(Rec r, List<VNode> news)
        {
            List<Rec> olds = r.kids;
            int oc = olds == null ? 0 : olds.Count;
            int nc = news == null ? 0 : news.Count;
            if (oc == 0 && nc == 0) return;
            if (nc > 0 && news.Contains(null)) { news = news.FindAll(n => n != null); nc = news.Count; }     // V.Add never stores null, but be safe

            VisualElement host = r.host;
            List<Rec> list = r.spare ?? new List<Rec>(nc);
            list.Clear();

            if (oc == 0)
            {
                for (int i = 0; i < nc; i++)
                {
                    if (news[i] == null) continue;
                    Rec c = Create(news[i], r, false);
                    list.Add(c);
                    host.Add(c.el);
                }
            }
            else
            {
                ChildMatcher.Result m = matcher.Match(olds, news, RecKind, RecKey, NodeKindOf, NodeKey);
                for (int j = 0; j < oc; j++)
                {
                    if (m.used[j]) continue;
                    Dispose(olds[j]);
                    olds[j].el.RemoveFromHierarchy();
                }
                for (int i = 0; i < nc; i++)
                {
                    int j = m.match[i];
                    Rec c;
                    if (j >= 0) { c = olds[j]; Patch(c, news[i]); }
                    else c = Create(news[i], r, false);
                    list.Add(c);
                }
                matcher.Return(m);

                // put the elements in the new order, moving only those that are out of place
                for (int i = 0; i < list.Count; i++)
                {
                    VisualElement e = list[i].el;
                    if (i < host.childCount && host[i] == e) continue;
                    e.RemoveFromHierarchy();
                    host.Insert(Math.Min(i, host.childCount), e);
                }
            }

            r.spare = olds;
            if (r.spare != null) r.spare.Clear();
            r.kids = list;
        }

        void Dispose(Rec r)
        {
            if (r.dead) return;
            r.dead = true;
            ElementCount--;
            if (r.kind == NodeKind.Scroll && r.key != null)
            {
                try { scrollMemory[r.key] = ((ScrollView)r.el).scrollOffset; } catch (Exception) { }
            }
            if (r.kind == NodeKind.Art) ((ArtElement)r.el).draw = null;
            if (r.kids != null) for (int i = 0; i < r.kids.Count; i++) Dispose(r.kids[i]);
            r.node = null;                                   // drop the closures of the last render
            r.pressed = false;
        }

        void Rewrite(Rec r)
        {
            if (r.dead) return;
            WriteComposite(r);
            if (r.animKind != TweenMath.None && !reducedMotion) AddTween(r);
            if (r.kids != null) for (int i = 0; i < r.kids.Count; i++) Rewrite(r.kids[i]);
        }

        // ================================================================== scroll

        void RestoreScroll(Rec r, ScrollView sv)
        {
            Vector2 offset;
            if (r.key == null || !scrollMemory.TryGetValue(r.key, out offset)) return;
            if (offset.x == 0f && offset.y == 0f) return;
            // the offset can only be applied once the content has a size: wait for its first layout
            EventCallback<GeometryChangedEvent> once = null;
            once = evt =>
            {
                sv.contentContainer.UnregisterCallback(once);
                try { sv.scrollOffset = offset; } catch (Exception) { }
            };
            sv.contentContainer.RegisterCallback(once);
        }

        // ================================================================== input

        VisualElement CreateInput(Rec r)
        {
            var tf = new TextField();
            tf.multiline = false;
            tf.isDelayed = false;
            VisualElement inner = null;
            try { inner = tf.Q((string)null, TextField.inputUssClassName) ?? tf.Q(TextField.textInputUssName, (string)null); }
            catch (Exception) { }
            if (inner != null)
            {
                // the node's own style draws the box; the theme's inner field must not add a second one
                IStyle s = inner.style;
                s.backgroundColor = Color.clear;
                s.borderLeftWidth = 0f; s.borderTopWidth = 0f; s.borderRightWidth = 0f; s.borderBottomWidth = 0f;
                s.paddingLeft = 0f; s.paddingTop = 0f; s.paddingRight = 0f; s.paddingBottom = 0f;
                s.marginLeft = 0f; s.marginTop = 0f; s.marginRight = 0f; s.marginBottom = 0f;
                s.flexGrow = 1f;
            }
            r.inputInner = inner;

            var ph = new Label();
            ph.ClearClassList();
            ph.pickingMode = PickingMode.Ignore;
            ph.style.position = Position.Absolute;
            ph.style.left = 0f; ph.style.top = 0f; ph.style.right = 0f; ph.style.bottom = 0f;
            ph.style.opacity = 0.5f;
            ph.style.display = DisplayStyle.None;
            tf.hierarchy.Add(ph);
            r.placeholder = ph;

            tf.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != tf || r.dead) return;
                string v = evt.newValue ?? "";
                r.text = v;
                UpdatePlaceholder(r);
                VNode n = r.node;
                if (n != null && n.onChange != null)
                {
                    try { n.onChange(v); } catch (Exception e) { Debug.LogException(e); }
                }
            });
            tf.RegisterCallback<GeometryChangedEvent>(evt => SyncInputColour(r));
            return tf;
        }

        void PatchInput(Rec r, VNode n, bool first, bool styleChanged)
        {
            var tf = (TextField)r.el;
            int max = n.maxLength > 0 ? n.maxLength : -1;
            if (tf.maxLength != max) tf.maxLength = max;
            string t = n.text ?? "";
            if (first || !string.Equals(tf.value, t))
            {
                tf.SetValueWithoutNotify(t);
                r.text = t;
            }
            if (first || !string.Equals(r.placeholderText, n.placeholder))
            {
                r.placeholderText = n.placeholder;
                r.placeholder.text = n.placeholder ?? "";
            }
            if (styleChanged)
            {
                // absolute children ignore the parent's padding, so mirror it to line the hint up with the typed text
                Style s = r.applied;
                IStyle ps = r.placeholder.style;
                ps.paddingLeft = s.pl ?? 0f; ps.paddingTop = s.pt ?? 0f; ps.paddingRight = s.pr ?? 0f; ps.paddingBottom = s.pb ?? 0f;
                if (r.inputInner != null && s.col.HasValue) r.inputInner.style.color = UnityPainterBackend.ToColor(s.col.Value);
                tf.schedule.Execute(() => SyncInputColour(r));
            }
            UpdatePlaceholder(r);
        }

        void UpdatePlaceholder(Rec r)
        {
            if (r.placeholder == null) return;
            bool show = string.IsNullOrEmpty(r.text) && !string.IsNullOrEmpty(r.placeholderText);
            r.placeholder.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The theme gives the inner field its own text colour; replace it with the colour the node resolved to.</summary>
        void SyncInputColour(Rec r)
        {
            if (r.dead || r.inputInner == null || r.el.panel == null) return;
            if (r.applied != null && r.applied.col.HasValue) return;      // already explicit
            try { r.inputInner.style.color = r.el.resolvedStyle.color; } catch (Exception) { }
        }

        // ================================================================== clicks and press feedback

        void AttachClick(Rec r)
        {
            // Registered BEFORE the Clickable so these still run when it stops the event's propagation.
            r.el.RegisterCallback<PointerDownEvent>(evt => SetPressed(r, true));
            r.el.RegisterCallback<PointerUpEvent>(evt => SetPressed(r, false));
            r.el.RegisterCallback<PointerLeaveEvent>(evt => SetPressed(r, false));
            r.el.RegisterCallback<PointerCancelEvent>(evt => SetPressed(r, false));
            r.el.RegisterCallback<PointerCaptureOutEvent>(evt => SetPressed(r, false));
            r.clickable = new Clickable(() => Click(r));
            r.el.AddManipulator(r.clickable);
        }

        void SetPressed(Rec r, bool down)
        {
            if (r.dead || r.kind != NodeKind.Button) return;      // only Buttons show press feedback
            if (r.pressed == down) return;
            r.pressed = down;
            AddTween(r);
        }

        void Click(Rec r)
        {
            if (r.dead) return;
            VNode n = r.node;
            if (n == null) return;

            // one physical tap = one click: ignore an ancestor firing for the same tap
            int frame = Time.frameCount;
            if (frame == lastClickFrame && lastClicked != null && IsAncestor(r, lastClicked)) return;
            lastClickFrame = frame;
            lastClicked = r;

            if (!n.disabled && playSfx != null)
            {
                string sound = n.sfx ?? (r.kind == NodeKind.Button ? "ui_tap" : null);
                if (!string.IsNullOrEmpty(sound))
                {
                    try { playSfx(sound); } catch (Exception e) { Debug.LogException(e); }
                }
            }
            if (n.onClick != null)
            {
                try { n.onClick(); } catch (Exception e) { Debug.LogException(e); }
            }
        }

        static bool IsAncestor(Rec maybeAncestor, Rec of)
        {
            for (Rec p = of.parent; p != null; p = p.parent) if (p == maybeAncestor) return true;
            return false;
        }

        // ================================================================== tweens / composite

        void AddTween(Rec r)
        {
            if (r.inTweens || r.dead) return;
            r.inTweens = true;
            tweens.Add(r);
        }

        /// <summary>Advances one record; false when it no longer needs per-frame updates.</summary>
        bool Step(Rec r, float dt)
        {
            bool alive = false;
            float target = r.pressed ? 1f : 0f;
            if (r.press != target)
            {
                r.press = TweenMath.Approach(r.press, target, dt, r.pressed ? 0.05f : 0.12f);
                if (r.press != target) alive = true;
            }
            if (r.enterKind != TweenMath.None)
            {
                float d = TweenMath.EnterDuration(r.enterKind);
                r.enterT = d > 0f ? r.enterT + dt / d : 1f;
                if (r.enterT >= 1f || reducedMotion) r.enterKind = TweenMath.None; else alive = true;
            }
            if (r.animKind != TweenMath.None && !reducedMotion) alive = true;
            WriteComposite(r);
            return alive;
        }

        /// <summary>Writes opacity, background and transform = node style x animation x press x disabled.</summary>
        void WriteComposite(Rec r)
        {
            Style s = r.applied;
            if (s == null) return;
            TweenPose pose = TweenPose.Identity;
            if (!reducedMotion)
            {
                if (r.animKind != TweenMath.None) pose = TweenMath.Loop(r.animKind, clock + r.phase);
                if (r.enterKind != TweenMath.None) pose = pose.Then(TweenMath.Enter(r.enterKind, r.enterT));
            }
            float press = r.press;

            Col? bg = s.bg;
            float opacity = (s.opacity ?? 1f) * pose.opacity * (r.disabled ? DisabledOpacity : 1f);
            if (press > 0f)
            {
                if (bg.HasValue)
                {
                    Col c = bg.Value;
                    float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                    Col toward = lum > 0.55f ? new Col(0f, 0f, 0f, c.a) : new Col(1f, 1f, 1f, c.a);
                    bg = Col.Lerp(c, toward, PressTint * press);
                }
                else opacity *= 1f - 0.2f * press;
            }
            float scale = (s.scale ?? 1f) * pose.scale * (reducedMotion ? 1f : 1f - PressScale * press);
            float rot = (s.rotate ?? 0f) + pose.rot;
            float tx = (s.tx ?? 0f) + pose.dx, ty = (s.ty ?? 0f) + pose.dy;

            IStyle st = r.el.style;
            if (opacity != r.wOpacity) { r.wOpacity = opacity; st.opacity = opacity; }
            if (!StyleApplier.Same(bg, r.wBg))
            {
                r.wBg = bg;
                st.backgroundColor = bg.HasValue ? UnityPainterBackend.ToColor(bg.Value) : Color.clear;
            }
            if (scale != r.wScale) { r.wScale = scale; st.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f))); }
            if (rot != r.wRot) { r.wRot = rot; st.rotate = new StyleRotate(new Rotate(new Angle(rot, AngleUnit.Degree))); }
            if (tx != r.wTx || ty != r.wTy)
            {
                r.wTx = tx; r.wTy = ty;
                st.translate = new StyleTranslate(new Translate(new Length(tx), new Length(ty), 0f));
            }
        }

        // ================================================================== art

        /// <summary>A VisualElement whose content is drawn by a VNode draw function through Painter2D.</summary>
        sealed class ArtElement : VisualElement
        {
            readonly UiRenderer owner;
            readonly UnityPainterBackend backend = new UnityPainterBackend();
            public DrawFn draw;

            public ArtElement(UiRenderer owner)
            {
                this.owner = owner;
                generateVisualContent += Generate;
                // a size change invalidates the drawing (art is a function of width and height)
                RegisterCallback<GeometryChangedEvent>(evt => MarkDirtyRepaint());
            }

            void Generate(MeshGenerationContext ctx)
            {
                DrawFn fn = draw;
                if (fn == null) return;
                Rect rc = contentRect;
                if (!(rc.width > 0.5f) || !(rc.height > 0.5f)) return;      // also rejects NaN before first layout
                try
                {
                    backend.Bind(ctx.painter2D, rc.x, rc.y);
                    fn(new Painter(backend), rc.width, rc.height, owner.ArtTime);
                }
                catch (Exception e)
                {
                    if (owner.artErrors++ < 5) Debug.LogException(e);
                }
                finally { backend.Unbind(); }
            }
        }
    }
}
