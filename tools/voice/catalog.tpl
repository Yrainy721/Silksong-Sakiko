<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; media-src blob:; connect-src 'none'; base-uri 'none'; form-action 'none'">
<title>祥之歌 · 语音目录</title>
<style>
:root{color-scheme:dark;--bg:#10111c;--panel:#191a29;--line:#34364b;--muted:#b6b4c9;--gold:#efd197;--mint:#9cdcca;--lav:#c9b9ff;--ink:#f4eff9}
*{box-sizing:border-box}body{margin:0;background:radial-gradient(ellipse at 79% -5%,#28263f,transparent 550px),var(--bg);font:15px/1.65 "Segoe UI","Microsoft YaHei UI",sans-serif;color:var(--ink);min-height:100vh}
main{max-width:1170px;margin:0 auto;padding:38px 36px 70px}header,.bar,.tabs,.filters,.tools,.foot,.left,.choose{display:flex;align-items:center;gap:12px;flex-wrap:wrap}header,.bar,.foot{justify-content:space-between}
.eyebrow,.mono,.count,.sec{font-family:Consolas,"Courier New",monospace}.eyebrow{font-size:12px;color:var(--gold);letter-spacing:3px;font-weight:bold}h1{font-family:"Songti SC","SimSun",serif;letter-spacing:.05em;line-height:1.3;margin:10px 0 4px;font-weight:600;font-size:clamp(28px,4vw,40px)}
.note,.foot,#summary,#check{font-size:13px;color:var(--muted)}a{color:var(--lav);text-decoration:none}a:hover{text-decoration:underline}.seal{width:65px;height:76px;color:var(--gold);margin-right:5px}button,select,input{font:inherit;color:inherit;border:1px solid #444660;background:#1c1e30;border-radius:8px;padding:9px 14px;line-height:1.4;min-height:40px}
button,select{cursor:pointer;font-size:14px}button:hover,select:hover{border-color:var(--lav)}button:disabled{opacity:.45;cursor:default}.primary{background:#ded3ff;color:#231939;border-color:transparent;font-weight:600}.primary:hover{background:#eee6ff}button:focus-visible,input:focus-visible,select:focus-visible,a:focus-visible{outline:2px solid var(--mint);outline-offset:3px}.tabs{margin:30px 0 18px;gap:10px;display:grid;grid-template-columns:repeat(4,1fr)}.tabs button{display:flex;flex-direction:column;align-items:flex-start;background:linear-gradient(130deg,#222334,#1a1b2b);border-color:var(--line);border-radius:12px;padding:16px 20px;text-align:left;color:var(--muted);gap:3px}
.count{font-size:32px;color:var(--ink);line-height:1.2}.unit{font-size:13px;padding-left:5px;color:var(--muted)}.tabs button:hover{border-color:var(--lav)}.tabs [aria-pressed=true]{border-color:#ab98e6;background:linear-gradient(135deg,#393357,#2e2a46);color:#ebe4ff}.tabs button:nth-child(3) .count{color:var(--mint)}.tabs button:last-child .count{color:var(--gold)}
.filters{gap:8px;margin:16px 0}.filters>*{flex:auto;min-width:0}.filters input{flex:1 1 210px;width:100%}.filters button{flex:0 0 auto}::placeholder{color:#a5a4bf}.shelf{background:#171927;border:1px solid var(--line);border-radius:12px;overflow:hidden}.bar{padding:12px 16px;gap:8px;border-bottom:1px solid var(--line);background:#1e2032}.bar button{font-size:13px;padding:6px 10px;min-height:32px}.scroll{max-height:min(740px,64vh);overflow:auto;scrollbar-color:#55526a #171927}
table{border-collapse:separate;border-spacing:0;width:100%;text-align:left;font-size:14px}th,td{padding:12px 16px;font-weight:400;border-bottom:1px solid #2a2d42}th{position:sticky;top:0;background:#232538;z-index:1;font-size:13px;color:#c1bcd6;white-space:nowrap}td{vertical-align:middle}tbody tr:hover{background:#222438}tbody tr:last-child td{border-bottom:0}.mono,.sec{font-size:14px;white-space:nowrap}.mono{color:#c5c5dc}.small{font-size:12px;color:var(--muted)}.person{color:var(--lav)}.green{color:var(--mint)}.old,.slot{color:var(--gold)}.slot{font:bold 12px Consolas,monospace;border-radius:4px;background:#3a3030;margin-left:7px;padding:3px 5px}.tag{font-size:12px;border:1px solid #484263;display:inline-block;border-radius:5px;padding:2px 7px;color:var(--lav);white-space:nowrap}.duo{color:var(--mint);border-color:#335151;background:#1b3339}
.play{padding:4px 10px;min-height:30px;color:var(--mint);font-size:13px}.listen{background:#23403f}.empty{text-align:center;color:var(--muted);padding:42px 12px}.foot{margin-top:16px;gap:6px}details{margin-top:18px;border-top:1px solid var(--line);padding:15px 0;font-size:14px;color:var(--muted)}summary{cursor:pointer;color:var(--ink)}p{margin:8px 0}#check{margin-top:6px;font-size:12px;max-width:430px}#check:empty{display:none}.tools{gap:8px}.right{text-align:right}.left{flex-wrap:nowrap}#notice{color:var(--gold);font-size:13px}
@media(max-width:800px){main{padding:24px 16px 46px}.tabs{grid-template-columns:1fr 1fr;gap:8px;margin:20px 0 10px}.tabs button{padding:12px 15px;gap:0}.count{font-size:25px}.right{text-align:left}.seal{width:47px;height:58px}.filters select{width:44%}.filters input{flex:1 0 100%}th,td{padding:10px}.scroll{max-height:65vh}.tools{margin-top:6px}}
@media(max-width:620px){table,tbody{display:block}thead{display:none}tr{display:grid;grid-template-columns:1fr auto;gap:4px 8px;align-items:center;padding:12px 15px;border-bottom:1px solid var(--line)}td{padding:0;border:0}td:nth-child(even){text-align:right}td:nth-child(1){grid-area:1/1}td:nth-child(2){grid-area:2/1}td:nth-child(3){grid-area:3/1}td:nth-child(4){grid-area:1/2}td:nth-child(5){grid-area:2/2;text-align:right}td:nth-child(6){grid-area:3/2}.empty{grid-column:1/-1}td .small{display:inline;margin-left:6px}.foot{display:block}.scroll{max-height:60vh}.note{font-size:12px}.filters{gap:6px}.filters button{flex:1}.bar{padding:10px}.tabs button{font-size:13px}.eyebrow{font-size:11px}.left{gap:8px}}
</style>
</head>
<body>
<main>
<header>
<div class="left">
<svg class="seal" viewBox="0 0 66 82" fill="none" stroke="currentColor" aria-hidden="true">
<path d="M33 2 61 21v37L33 80 5 58V21Z" opacity=".5"/><path d="M33 9 55 24v31L33 73 11 55V24Z" opacity=".3"/><path d="M33 1 37 8 33 15 29 8Z" fill="currentColor"/><path d="M22 49V31L44 24V44M22 36 44 29" stroke-width="2.3"/><g fill="currentColor"><ellipse cx="18.8" cy="50" rx="4.2" ry="3" transform="rotate(-22 18.8 50)"/><ellipse cx="40.8" cy="45" rx="4.2" ry="3" transform="rotate(-22 40.8 45)"/><path d="M33 52q0 9 6 9-6 0-6 9 0-9-6-9 6 0 6-9Z"/></g>
</svg>
<div><div class="eyebrow">SAKISONG　/　ARCHIVE</div><h1>祥子语音目录</h1><div class="note" id="intro"></div></div>
</div>
<div class="right"><div class="tools"><button id="clear" hidden>清空比对</button><button id="pick" class="primary">比对本地录音</button><button id="export">导出筛选结果 ↓</button></div>
<input type="file" id="file" accept=".wav,.mp3,.ogg" multiple hidden><div id="check" role="status"></div></div>
</header>
<nav class="tabs" id="tabs" aria-label="快捷筛选"></nav>
<div class="filters">
<input id="q" type="search" aria-label="搜索目录" placeholder="搜索编号、场景、发言人…">
<select id="group" aria-label="大类"><option value="">所有场景</option></select>
<select id="speaker" aria-label="发言人"><option value="">所有标注</option></select>
<select id="length" aria-label="时长"><option value="">全部时长</option><option value="850">≤ 0.85 秒</option><option value="1000">≤ 1 秒</option><option value="1550">≤ 1.55 秒</option><option value="3500">≤ 3.5 秒</option><option value="history">旧记录参考</option></select>
<select id="local" aria-label="录音匹配"><option value="">本地状态</option><option value="yes">已匹配</option><option value="no">未匹配</option><option value="many">编号重复</option></select>
<button id="reset">重置</button>
</div>
<div class="shelf"><div class="bar">
<span id="summary" aria-live="polite"></span>
<div class="tools"><button id="stop" hidden>停止试听</button><button id="order">网页顺序 ⇅</button></div>
</div>
<div id="notice" role="alert"></div>
<div class="scroll" id="scroll" tabindex="0" aria-label="语音结果">
<table>
<thead><tr><th>目录编号</th><th>场景 · 大类</th><th>页面标注</th><th>条目类型</th><th>时长</th><th>本地录音</th></tr></thead>
<tbody id="rows"></tbody>
</table></div></div>
<div class="foot"><span id="times"></span><span><a href="https://haneoka.com/jp/zh-CN/characters/10/voices/" target="_blank" rel="noreferrer noopener">Haneoka · 日服中文页 ↗</a>　<span id="time"></span>　·　<a href="语音整理台.html" target="_blank" rel="noopener">打开语音整理台 ↗</a></span></div>
<details><summary>如何核对本地录音和 V4.4.1 语音位</summary>
<p>编号按本次网页顺序生成。V056-01 表示第 56 个条目的第一句，页面增删条目后编号可能变化。发言人取自网页标注，多人标注无法确定每位角色是否都开口。</p>
<p>点击「比对本地录音」，选择你有权使用的 WAV、OGG 或 MP3。用 V056-01.wav 或 V056-01_说明.wav 这样的文件名，也可以用 S1、S2、R1、R2 这四个候选编号。编号重复时请先核对。文件只在本机试听，刷新页面即可清空。</p>
<p>金色编号是祥睦技能对答的候选顺序，S 组祥子先说，R 组小睦先说。匹配只看文件名，时长与发言人来自目录。将选好的本地片段交给「语音整理台」剪辑后再放入游戏。其他语音位可以自由选材。</p>
<p>这里不包含任何录音。导出的 CSV 只保存筛选后的目录文字、时长和本地匹配状态。更新时请保留原目录备份，并关闭已打开的 CSV 表格。</p>
</details></main>
<script>
'use strict';
const data=__DATA__;
const $=id=>document.getElementById(id), all=data.rows;
const unique=a=>[...new Set(a)], groups=a=>unique(a.map(r=>r[1])).length;
const tests=[r=>true,r=>r[5]==='祥子',r=>r[6]==='祥睦对答',r=>r[5].includes('、')];
let tab=0,order=0,visible=[],audio=null,src=null,playing=null,files=new Map();
const add=(p,tag,text,cls)=>{const el=document.createElement(tag);if(cls)el.className=cls;el.textContent=text;p.append(el);return el};
$('intro').textContent=groups(all)+' 个网页条目　·　'+all.length+' 行语音标注　·　无内置录音';
$('time').textContent=data.time;
const ref=all.filter(r=>r[8]==='旧记录参考').length, unknown=all.filter(r=>r[7]==null).length;
$('times').textContent='时长取自网页。'+ref+' 行采用旧记录，以 ≈ 标明。'+(unknown?unknown+' 行暂无时长。':'')+' 仅本机比对。';
['全部语音','仅标注祥子','祥睦对答','多人标注'].forEach((name,i)=>{
 const rows=all.filter(tests[i]),b=add($('tabs'),'button','');
 b.id='tab'+i;const num=add(b,'span',i===2?groups(rows):rows.length,'count');
 add(num,'span',i===2?'组':'行','unit');add(b,'span',name);
 b.onclick=()=>{tab=i;refresh()};
});
for(const v of unique(all.map(r=>r[3])))$('group').add(new Option(v,v));
for(const v of unique(all.map(r=>r[5])).filter(s=>!s.includes('、')))$('speaker').add(new Option('仅 '+v,v));
const matched=r=>files.get(r[0])||[];
const status=r=>['未匹配','已匹配','编号重复'][Math.min(2,matched(r).length)];
function stop(){
 if(audio){audio.pause();audio.removeAttribute('src');audio.load();audio=null}
 if(src)URL.revokeObjectURL(src);
 if(playing){playing.textContent='试听';playing.classList.remove('listen')}
 playing=null;src=null;$('stop').hidden=true;
}
function play(b,f){
 const same=playing===b;stop();if(same)return;
 $('notice').textContent='';playing=b;b.textContent='停止';b.classList.add('listen');$('stop').hidden=false;
 src=URL.createObjectURL(f);const a=audio=new Audio(src);a.volume=.65;
 const fail=()=>{if(a===audio){stop();$('notice').textContent='　此文件无法在当前浏览器播放，请检查音频格式。'}};
 a.onended=()=>{if(a===audio)stop()};a.onerror=fail;a.play().catch(fail);
}
function refresh(){
 stop();$('notice').textContent='';
 [...$('tabs').children].forEach((b,i)=>b.setAttribute('aria-pressed',String(i===tab)));
 const q=$('q').value.toLowerCase().trim().split(/\s+/),grp=$('group').value,sp=$('speaker').value,t=$('length').value,local=$('local').value;
 visible=all.filter(r=>tests[tab](r)&&(!grp||grp===r[3])&&(!sp||sp===r[5])&&
   (!t||(t==='history'?r[8]==='旧记录参考':r[7]>0&&r[7]<=Number(t)))&&
   (!local||['no','yes','many'][Math.min(2,matched(r).length)]===local)&&
   q.every(w=>[r[0],r[3],r[4],r[5],r[6],r[9]].join(' ').toLowerCase().includes(w)));
 if(order)visible.sort((a,b)=>!a[7]?(!b[7]?0:1):!b[7]?-1:order*(a[7]-b[7]));
 $('order').textContent=order===0?'网页顺序 ⇅':order===1?'时长从短到长 ↑':'时长从长到短 ↓';
 $('summary').textContent=groups(visible)+' 个条目　/　'+visible.length+' 行　·　'+visible.filter(r=>matched(r).length===1).length+' 行匹配本地文件';
 $('export').disabled=!visible.length;
 const frag=document.createDocumentFragment();
 for(const r of visible){
   const tr=add(frag,'tr','');add(tr,'td',r[0],'mono');
   const scene=add(tr,'td',r[4]);add(scene,'div',r[3],'small');
   const who=add(tr,'td',r[5],r[5]==='睦'?'green':r[5]==='祥子'?'person':'');
   if(r[9])add(who,'span',r[9],'slot');
   add(add(tr,'td',''),'span',r[6],r[6]==='祥睦对答'?'tag duo':'tag');
   const old=r[8]==='旧记录参考';
   add(tr,'td',r[7]?(old?'≈ ':'')+(r[7]/1000).toFixed(3)+' s':'—',old?'sec old':'sec').title=r[8];
   const here=matched(r),cell=add(tr,'td','');
   if(here.length===1){const b=add(cell,'button','试听','play');b.title=here[0].name;b.setAttribute('aria-label','试听 '+r[0]);b.onclick=()=>play(b,here[0])}
   else {add(cell,'span',here.length?'重复 × '+here.length:'—',here.length?'old':'small');cell.title=here.map(f=>f.name).join('\n')}
 }
 if(visible.length===0)add(add(frag,'tr',''),'td','没有符合条件的条目，试试重置筛选。','empty').colSpan=6;
 $('rows').replaceChildren(frag);$('scroll').scrollTop=0;
}
const fields=['q','group','speaker','local','length'];
fields.forEach(id=>$(id).addEventListener('input',refresh));
$('reset').onclick=()=>{fields.forEach(id=>$(id).value='');order=tab=0;refresh()};
$('order').onclick=()=>{order=order===0?1:order===1?-1:0;refresh()};
$('stop').onclick=stop;window.addEventListener('pagehide',stop);
$('pick').onclick=()=>$('file').click();
$('clear').onclick=()=>{files.clear();$('local').value='';$('check').textContent='';$('clear').hidden=true;refresh()};
$('file').onchange=e=>{
 if(!e.target.files.length)return;
 files.clear();let skip=0;
 for(const f of e.target.files){
   const m=/^(V\d{3,}-\d{2,}|[SR][12])(?:[-_\s].*)?\.(wav|mp3|ogg)$/i.exec(f.name);
   const candidates=m?all.filter(r=>r[0]===m[1].toUpperCase()||r[9]===m[1].toUpperCase()):[];
   if(candidates.length!==1||!f.size){skip++;continue}
   const r=candidates[0];if(!files.has(r[0]))files.set(r[0],[]);files.get(r[0]).push(f);
 }
 const dup=[...files.values()].filter(a=>a.length>1).length;
 $('check').textContent='匹配 '+(files.size-dup)+' 行 · 重复 '+dup+' 行 · 跳过 '+skip+' 个文件';
 $('clear').hidden=false;e.target.value='';refresh();
};
$('export').onclick=()=>{
 const quote=x=>{let s=String(x??'');if(/^\s*[=+\-@]/.test(s))s="'"+s;return '"'+s.replace(/"/g,'""')+'"'};
 const csv=[[...data.header,'本地比对'],...visible.map(r=>[...r,status(r)])].map(row=>row.map(quote).join(',')).join('\r\n');
 const u=URL.createObjectURL(new Blob(['\uFEFF',csv],{type:'text/csv;charset=utf-8'}));
 const a=add(document.body,'a','');a.download='祥子语音筛选-'+visible.length+'行.csv';a.href=u;a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(u),2000);
};
refresh();
</script></body></html>
