using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Area69.Art;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>What one render of the tree produced: the HTML plus the handlers the page can call back by index.</summary>
    sealed class Rendered
    {
        public string html = "";
        public readonly List<VNode> clickable = new List<VNode>();
        public readonly List<VNode> inputs = new List<VNode>();
        public readonly List<string[]> ids = new List<string[]>();      // { id, kind, disabled, clickIndex }
        public readonly List<string> artErrors = new List<string>();
        public int nodes;
    }

    /// <summary>
    /// VNode tree → HTML. Emulates the host defaults documented in VNode.cs exactly: flex column, position relative,
    /// align-items stretch, flex-shrink 0, min-size 0, border-box, overflow visible, no text wrapping unless asked,
    /// and only Button / Input / Scroll nodes take pointer input.
    /// </summary>
    static class Html
    {
        public static string FontDir = "";
        static readonly Dictionary<string, string> artCache = new Dictionary<string, string>();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string Px(float v) { return Math.Round(v, 2).ToString("0.##", Inv) + "px"; }
        static string Num(float v) { return Math.Round(v, 3).ToString("0.###", Inv); }

        public static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        /// <summary>Escapes text, then re-enables the three rich-text tags the contract allows.</summary>
        public static string Rich(string s)
        {
            string e = Esc(s);
            if (e.IndexOf("&lt;", StringComparison.Ordinal) < 0) return e;
            e = e.Replace("&lt;b&gt;", "<b>").Replace("&lt;/b&gt;", "</b>").Replace("&lt;i&gt;", "<i>").Replace("&lt;/i&gt;", "</i>").Replace("&lt;/color&gt;", "</span>");
            int at = 0;
            while ((at = e.IndexOf("&lt;color=#", at, StringComparison.Ordinal)) >= 0)
            {
                int end = e.IndexOf("&gt;", at, StringComparison.Ordinal);
                if (end < 0) break;
                string col = e.Substring(at + 10, end - at - 10);
                bool ok = col.Length == 7 || col.Length == 9;
                for (int i = 1; ok && i < col.Length; i++) ok = Uri.IsHexDigit(col[i]);
                if (!ok) { at = end; continue; }
                e = e.Substring(0, at) + "<span style=\"color:" + col + "\">" + e.Substring(end + 4);
            }
            return e;
        }

        public static Rendered Render(VNode root, double time)
        {
            var r = new Rendered();
            var sb = new StringBuilder(64 * 1024);
            Node(root, sb, r, "r", time, null);
            r.html = sb.ToString();
            return r;
        }

        static string Family(FontId f)
        {
            switch (f)
            {
                case FontId.Bold: return "font-family:'Chakra Petch';font-weight:700;";
                case FontId.Display: return "font-family:'Bangers';font-weight:400;";
                case FontId.Typewriter: return "font-family:'Special Elite';font-weight:400;";
                case FontId.Terminal: return "font-family:'VT323';font-weight:400;";
                default: return "font-family:'Chakra Petch';font-weight:400;";
            }
        }

        static void Css(StringBuilder sb, Style s, VNode n)
        {
            if (s.hidden == true) sb.Append("display:none;");
            if (n.kind != NodeKind.Text && n.kind != NodeKind.Input)
            {
                if (s.dir == Dir.Row) sb.Append("flex-direction:row;");
                if (s.wrapItems == true) sb.Append("flex-wrap:wrap;");
                if (s.justify.HasValue)
                    switch (s.justify.Value)
                    {
                        case Justify.Center: sb.Append("justify-content:center;"); break;
                        case Justify.End: sb.Append("justify-content:flex-end;"); break;
                        case Justify.Between: sb.Append("justify-content:space-between;"); break;
                        case Justify.Around: sb.Append("justify-content:space-around;"); break;
                    }
                if (s.align.HasValue)
                    switch (s.align.Value)
                    {
                        case Align.Start: sb.Append("align-items:flex-start;"); break;
                        case Align.Center: sb.Append("align-items:center;"); break;
                        case Align.End: sb.Append("align-items:flex-end;"); break;
                    }
            }
            if (s.alignSelf.HasValue)
                switch (s.alignSelf.Value)
                {
                    case Align.Start: sb.Append("align-self:flex-start;"); break;
                    case Align.Center: sb.Append("align-self:center;"); break;
                    case Align.End: sb.Append("align-self:flex-end;"); break;
                    case Align.Stretch: sb.Append("align-self:stretch;"); break;
                }
            if (s.grow.HasValue) sb.Append("flex-grow:").Append(Num(s.grow.Value)).Append(';');
            if (s.shrink.HasValue) sb.Append("flex-shrink:").Append(Num(s.shrink.Value)).Append(';');
            if (s.basis.HasValue) sb.Append("flex-basis:").Append(Px(s.basis.Value)).Append(';');
            if (s.wPct.HasValue) sb.Append("width:").Append(Num(s.wPct.Value)).Append("%;"); else if (s.w.HasValue) sb.Append("width:").Append(Px(s.w.Value)).Append(';');
            if (s.hPct.HasValue) sb.Append("height:").Append(Num(s.hPct.Value)).Append("%;"); else if (s.h.HasValue) sb.Append("height:").Append(Px(s.h.Value)).Append(';');
            if (s.minW.HasValue) sb.Append("min-width:").Append(Px(s.minW.Value)).Append(';');
            if (s.minH.HasValue) sb.Append("min-height:").Append(Px(s.minH.Value)).Append(';');
            if (s.maxW.HasValue) sb.Append("max-width:").Append(Px(s.maxW.Value)).Append(';');
            if (s.maxH.HasValue) sb.Append("max-height:").Append(Px(s.maxH.Value)).Append(';');
            if (s.ml.HasValue || s.mt.HasValue || s.mr.HasValue || s.mb.HasValue)
                sb.Append("margin:").Append(Px(s.mt ?? 0)).Append(' ').Append(Px(s.mr ?? 0)).Append(' ').Append(Px(s.mb ?? 0)).Append(' ').Append(Px(s.ml ?? 0)).Append(';');
            if (s.pl.HasValue || s.pt.HasValue || s.pr.HasValue || s.pb.HasValue)
                sb.Append("padding:").Append(Px(s.pt ?? 0)).Append(' ').Append(Px(s.pr ?? 0)).Append(' ').Append(Px(s.pb ?? 0)).Append(' ').Append(Px(s.pl ?? 0)).Append(';');
            if (s.absolute == true)
            {
                sb.Append("position:absolute;");
                if (s.left.HasValue) sb.Append("left:").Append(Px(s.left.Value)).Append(';');
                if (s.top.HasValue) sb.Append("top:").Append(Px(s.top.Value)).Append(';');
                if (s.right.HasValue) sb.Append("right:").Append(Px(s.right.Value)).Append(';');
                if (s.bottom.HasValue) sb.Append("bottom:").Append(Px(s.bottom.Value)).Append(';');
            }
            if (s.clip == true && n.kind != NodeKind.Scroll) sb.Append("overflow:hidden;");
            if (s.bg.HasValue) sb.Append("background-color:").Append(s.bg.Value.Css()).Append(';');
            if (s.bg.HasValue && s.bg2.HasValue) sb.Append("background-image:linear-gradient(").Append(s.bg.Value.Css()).Append(',').Append(s.bg2.Value.Css()).Append(");");
            if (s.border.HasValue || s.borderT.HasValue || s.borderB.HasValue || s.borderL.HasValue || s.borderR.HasValue)
            {
                float b = s.border ?? 0;
                sb.Append("border-style:solid;border-width:").Append(Px(s.borderT ?? b)).Append(' ').Append(Px(s.borderR ?? b)).Append(' ').Append(Px(s.borderB ?? b)).Append(' ').Append(Px(s.borderL ?? b)).Append(';');
                if (s.borderColT.HasValue || s.borderColB.HasValue || s.borderColL.HasValue || s.borderColR.HasValue)
                    sb.Append("border-color:").Append(s.SideCol(0).Css()).Append(' ').Append(s.SideCol(1).Css()).Append(' ').Append(s.SideCol(2).Css()).Append(' ').Append(s.SideCol(3).Css()).Append(';');
                else sb.Append("border-color:").Append((s.borderCol ?? Col.Clear).Css()).Append(';');
            }
            if (s.radius.HasValue) sb.Append("border-radius:").Append(Px(s.radius.Value)).Append(';');
            if (s.opacity.HasValue) sb.Append("opacity:").Append(Num(s.opacity.Value)).Append(';');
            if (s.col.HasValue) sb.Append("color:").Append(s.col.Value.Css()).Append(';');
            if (s.size.HasValue) sb.Append("font-size:").Append(Px(s.size.Value)).Append(';');
            if (s.font.HasValue) sb.Append(Family(s.font.Value));
            if (s.textAlign.HasValue) sb.Append("text-align:").Append(s.textAlign.Value == TextAlign.Center ? "center" : s.textAlign.Value == TextAlign.Right ? "right" : "left").Append(';');
            if (s.ellipsis == true) sb.Append("white-space:pre;overflow:hidden;text-overflow:ellipsis;");
            else if (s.wrap.HasValue) sb.Append(s.wrap.Value ? "white-space:pre-wrap;overflow-wrap:break-word;" : "white-space:pre;");
            if (s.spacing.HasValue) sb.Append("letter-spacing:").Append(Px(s.spacing.Value)).Append(';');
            if (s.rotate.HasValue || s.scale.HasValue || s.tx.HasValue || s.ty.HasValue)
            {
                sb.Append("transform:");
                if (s.tx.HasValue || s.ty.HasValue) sb.Append("translate(").Append(Px(s.tx ?? 0)).Append(',').Append(Px(s.ty ?? 0)).Append(") ");
                if (s.rotate.HasValue) sb.Append("rotate(").Append(Num(s.rotate.Value)).Append("deg) ");
                if (s.scale.HasValue) sb.Append("scale(").Append(Num(s.scale.Value)).Append(')');
                sb.Append(';');
            }
        }

        static void Node(VNode n, StringBuilder sb, Rendered r, string k, double time, Rendered unused)
        {
            r.nodes++;
            var s = UiTheme.Resolve(n);
            bool input = n.kind == NodeKind.Input;
            int clickIndex = -1;
            sb.Append(input ? "<input" : "<div").Append(" class=\"n");
            if (n.kind == NodeKind.Text) sb.Append(" t");
            if (n.kind == NodeKind.Scroll) sb.Append(s.dir == Dir.Row ? " sc h" : " sc");
            // as on device: only nodes with a handler take the pointer, and only Buttons show press feedback
            if (n.kind == NodeKind.Button) sb.Append(" b bt"); else if (n.onClick != null && !input) sb.Append(" b");
            if (n.disabled) sb.Append(" off");
            if (!string.IsNullOrEmpty(n.anim)) sb.Append(" a-").Append(Esc(n.anim));
            sb.Append('"');
            if (n.id != null) sb.Append(" data-id=\"").Append(Esc(n.id)).Append('"');
            sb.Append(" data-k=\"").Append(Esc(k)).Append('"');
            if (!string.IsNullOrEmpty(n.enter)) sb.Append(" data-enter=\"").Append(Esc(n.enter)).Append('"');
            if (n.kind == NodeKind.Scroll) sb.Append(" data-scroll=\"1\"");
            if (input)
            {
                clickIndex = r.inputs.Count; r.inputs.Add(n);
                sb.Append(" data-i=\"").Append(clickIndex).Append("\" type=\"text\" autocomplete=\"off\" spellcheck=\"false\" maxlength=\"").Append(n.maxLength).Append("\" value=\"").Append(Esc(n.text)).Append("\" placeholder=\"").Append(Esc(n.placeholder)).Append('"');
            }
            else if (n.onClick != null)
            {
                clickIndex = r.clickable.Count; r.clickable.Add(n);
                sb.Append(" data-c=\"").Append(clickIndex).Append('"');
                if (n.sfx != null) sb.Append(" data-sfx=\"").Append(Esc(n.sfx)).Append('"');
            }
            if (n.id != null) r.ids.Add(new[] { n.id, n.kind.ToString(), n.disabled ? "1" : "0", input ? "i" + clickIndex : clickIndex.ToString(Inv) });
            sb.Append(" style=\"");
            Css(sb, s, n);
            // a delayed entrance holds its first keyframe until it plays (the class is only added on first sight)
            if (!string.IsNullOrEmpty(n.enter) && n.enterDelay > 0f) sb.Append("animation-delay:").Append(Num(n.enterDelay)).Append("s;animation-fill-mode:backwards;");
            sb.Append('"');
            if (input) { sb.Append("/>"); return; }
            sb.Append('>');
            if (n.kind == NodeKind.Text) sb.Append(Rich(n.text));
            else if (n.kind == NodeKind.Art) sb.Append(Art(n, s, time, r));
            if (n.kids != null)
                for (int i = 0; i < n.kids.Count; i++)
                {
                    var c = n.kids[i];
                    if (c == null) continue;
                    Node(c, sb, r, k + "/" + (c.key ?? i.ToString(Inv)), time, null);
                }
            sb.Append("</div>");
        }

        static string Art(VNode n, Style s, double time, Rendered r)
        {
            float w = s.w ?? 0, h = s.h ?? 0;
            if (n.draw == null || w <= 0 || h <= 0) return "";
            string key = n.animated || n.drawKey == null ? null : n.drawKey + "@" + Num(w) + "x" + Num(h);
            string svg;
            if (key != null && artCache.TryGetValue(key, out svg)) return svg;
            try
            {
                var backend = new SvgBackend();   // the artist's own SVG emitter, so the preview shows exactly what share cards and art dumps show
                n.draw(new Painter(backend), w, h, n.animated ? (float)time : 0f);
                svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + Num(w) + "\" height=\"" + Num(h) + "\" viewBox=\"0 0 " + Num(w) + " " + Num(h) + "\" style=\"display:block;overflow:visible\">" + backend.Inner() + "</svg>";
            }
            catch (Exception e)
            {
                string msg = (n.drawKey ?? "art") + ": " + e.GetType().Name + ": " + e.Message;
                if (r != null && !r.artErrors.Contains(msg)) r.artErrors.Add(msg);
                svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + Num(w) + "\" height=\"" + Num(h) + "\"><rect width=\"100%\" height=\"100%\" fill=\"#802020\"/></svg>";
            }
            if (key != null) { if (artCache.Count > 4000) artCache.Clear(); artCache[key] = svg; }
            return svg;
        }

        // ------------------------------------------------------------------ page shell

        public const string BaseCss = @"
html,body{margin:0;height:100%;background:#000;overflow:hidden}
#stage{position:absolute;left:0;top:0;transform-origin:0 0;height:720px;line-height:1.22;white-space:pre;-webkit-font-smoothing:antialiased;text-rendering:optimizeLegibility}
.n{display:flex;flex-direction:column;position:relative;align-items:stretch;flex-shrink:0;min-width:0;min-height:0;box-sizing:border-box;border:0 solid transparent;margin:0;padding:0;pointer-events:none}
.t{display:block}
.sc{overflow:hidden auto;scrollbar-width:none;pointer-events:auto}
.sc.h{overflow:auto hidden}
.sc::-webkit-scrollbar{display:none}
.b{pointer-events:auto;user-select:none;-webkit-user-select:none;-webkit-tap-highlight-color:transparent}
.bt{cursor:pointer}
.bt:active{filter:brightness(1.1);scale:.96;translate:0 2px}
.off{opacity:.62}
input.n{display:block;font:inherit;outline:none;pointer-events:auto;white-space:pre}
input.n::placeholder{color:inherit;opacity:.4}
@keyframes a-bob{0%,100%{translate:0 0}50%{translate:0 -6px}}
@keyframes a-pulse{0%,100%{opacity:1}50%{opacity:.45}}
@keyframes a-spin{to{rotate:360deg}}
@keyframes a-wobble{0%,100%{rotate:-3deg}50%{rotate:3deg}}
@keyframes a-blink{0%,49%{opacity:1}50%,100%{opacity:0}}
@keyframes a-shake{0%,100%{translate:0 0}25%{translate:-3px 0}75%{translate:3px 0}}
@keyframes a-float{0%,100%{translate:0 0}50%{translate:0 -10px}}
.a-bob{animation:a-bob 1.3s ease-in-out infinite}.a-pulse{animation:a-pulse 1.1s ease-in-out infinite}.a-spin{animation:a-spin 2s linear infinite}
.a-wobble{animation:a-wobble 1.6s ease-in-out infinite}.a-blink{animation:a-blink 1s steps(1) infinite}.a-shake{animation:a-shake .35s linear infinite}.a-float{animation:a-float 3s ease-in-out infinite}
@keyframes e-pop{from{scale:.86;opacity:0}to{scale:1;opacity:1}}
@keyframes e-fade{from{opacity:0}to{opacity:1}}
@keyframes e-slideup{from{translate:0 28px;opacity:0}to{translate:0 0;opacity:1}}
@keyframes e-slidedown{from{translate:0 -28px;opacity:0}to{translate:0 0;opacity:1}}
@keyframes e-slideleft{from{translate:40px 0;opacity:0}to{translate:0 0;opacity:1}}
@keyframes e-stamp{from{scale:2.2;opacity:0}to{scale:1;opacity:1}}
.e-pop{animation:e-pop .18s ease-out}.e-fade{animation:e-fade .2s ease-out}.e-slideup{animation:e-slideup .2s ease-out}.e-slidedown{animation:e-slidedown .2s ease-out}.e-slideleft{animation:e-slideleft .2s ease-out}.e-stamp{animation:e-stamp .22s ease-in}
.still *{animation:none!important}
#err{position:fixed;left:0;right:0;bottom:0;max-height:45%;overflow:auto;background:#7a1010;color:#fff;font:13px monospace;white-space:pre-wrap;padding:8px;display:none;z-index:9}
#hostdlg{position:fixed;inset:0;background:rgba(0,0,0,.7);display:none;align-items:center;justify-content:center;z-index:8;font:16px sans-serif}
#hostdlg div{background:#fff;color:#111;padding:24px;border-radius:8px;max-width:420px}
#hostdlg button{font:16px sans-serif;padding:10px 18px;margin:14px 8px 0 0}
";

        public static string FontFaces(bool embed)
        {
            var sb = new StringBuilder();
            string[][] f =
            {
                new[] { "Chakra Petch", "400", "ChakraPetch-Regular.ttf" }, new[] { "Chakra Petch", "700", "ChakraPetch-Bold.ttf" },
                new[] { "Bangers", "400", "Bangers-Regular.ttf" }, new[] { "Special Elite", "400", "SpecialElite-Regular.ttf" }, new[] { "VT323", "400", "VT323-Regular.ttf" },
            };
            for (int i = 0; i < f.Length; i++)
            {
                string src = "/fonts/" + f[i][2];
                if (embed)
                {
                    string path = Path.Combine(FontDir, f[i][2]);
                    if (!File.Exists(path)) continue;
                    src = "data:font/ttf;base64," + Convert.ToBase64String(File.ReadAllBytes(path));
                }
                sb.Append("@font-face{font-family:'").Append(f[i][0]).Append("';font-weight:").Append(f[i][1]).Append(";src:url(").Append(src).Append(") format('truetype');font-display:block}\n");
            }
            return sb.ToString();
        }

        /// <summary>A self-contained HTML document showing one tree (static screenshots, share cards).</summary>
        public static string Standalone(VNode root, float width, float height, string title)
        {
            var r = Render(V.Box("root", root).St(new Style().Size(width, height)), 0);
            return "<!doctype html><html><head><meta charset=\"utf-8\"><title>" + Esc(title) + "</title><style>" + FontFaces(true) + BaseCss
                + "#stage{height:" + Px(height) + ";width:" + Px(width) + "}</style></head><body><div id=\"stage\" class=\"still\">" + r.html + "</div></body></html>";
        }

        public const string PageJs = @"
(function(){
  var stage=document.getElementById('stage'), err=document.getElementById('err'), dlg=document.getElementById('hostdlg');
  var ver=-1, W=0, chain=Promise.resolve(), pending=0, seen={};
  function apply(j){
    if(j.html!==undefined){
      var sc={}; stage.querySelectorAll('[data-scroll]').forEach(function(e){ sc[e.dataset.k]=[e.scrollLeft,e.scrollTop]; });
      var ae=document.activeElement, fid=null, sel=null;
      if(ae&&ae.tagName==='INPUT'&&ae.dataset.id){ fid=ae.dataset.id; sel=[ae.selectionStart,ae.selectionEnd,ae.value]; }
      stage.style.width=j.width+'px';
      stage.innerHTML=j.html;
      stage.querySelectorAll('[data-scroll]').forEach(function(e){ var p=sc[e.dataset.k]; if(p){ e.scrollLeft=p[0]; e.scrollTop=p[1]; } });
      var now={};
      stage.querySelectorAll('[data-enter]').forEach(function(e){ now[e.dataset.k]=1; if(!seen[e.dataset.k]) e.classList.add('e-'+e.dataset.enter); });
      seen=now;
      if(fid){ var el=stage.querySelector('input[data-id=""'+fid+'""]'); if(el){ el.focus(); try{ el.setSelectionRange(sel[0],sel[1]); }catch(x){} } }
      if(W!==j.width){ W=j.width; fit(); }
    }
    ver=j.version;
    if(j.purchase){ dlg.style.display='flex'; dlg.querySelector('p').textContent='SANDBOX STORE: buy ""'+j.purchase+'""? No money changes hands.'; } else dlg.style.display='none';
    if(j.quit){ document.title='AREA 69 (quit requested)'; }
  }
  function post(url,body){
    pending++;
    chain=chain.then(function(){
      return fetch(url.replace('{v}',ver),{method:'POST',body:body===undefined?'':body}).then(function(r){
        if(r.status===200) return r.json().then(apply);
        if(r.status===500) return r.text().then(function(t){ err.style.display='block'; err.textContent=t; });
      }).catch(function(e){}).then(function(){ pending--; });
    });
    return chain;
  }
  function fit(){
    var a=innerWidth/innerHeight, w=Math.max(1280,Math.min(1680,Math.round(720*a)));
    var cw=W||w, s=Math.min(innerWidth/cw, innerHeight/720);
    stage.style.transform='translate('+Math.round((innerWidth-cw*s)/2)+'px,'+Math.round((innerHeight-720*s)/2)+'px) scale('+s+')';
    return w;
  }
  function size(){ var w=fit(); post('/api/size?w='+w+'&v={v}'); }
  stage.addEventListener('click',function(e){ var el=e.target.closest('[data-c]'); if(!el) return; post('/api/click?c='+el.dataset.c+'&v={v}'); });
  stage.addEventListener('input',function(e){ var el=e.target; if(el.dataset.i!==undefined) post('/api/input?c='+el.dataset.i+'&v={v}', el.value); });
  document.addEventListener('keydown',function(e){ if(e.key==='Escape') post('/api/back?v={v}'); });
  dlg.querySelector('[data-id=""host.purchase.ok""]').addEventListener('click',function(){ post('/api/purchase?ok=1&v={v}'); });
  dlg.querySelector('[data-id=""host.purchase.cancel""]').addEventListener('click',function(){ post('/api/purchase?ok=0&v={v}'); });
  addEventListener('resize',size);
  size();
  setInterval(function(){ if(pending===0) post('/api/frame?v={v}'); },250);
  window.__a69={ pending:function(){return pending;}, version:function(){return ver;}, post:post };
})();
";

        public static string Page()
        {
            return "<!doctype html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>AREA 69 preview</title><style>"
                + FontFaces(false) + BaseCss + "</style></head><body><div id=\"stage\"></div><div id=\"err\"></div>"
                + "<div id=\"hostdlg\"><div><p></p><button data-id=\"host.purchase.ok\">Confirm purchase</button><button data-id=\"host.purchase.cancel\">Cancel</button></div></div>"
                + "<script>" + PageJs + "</script></body></html>";
        }
    }
}
