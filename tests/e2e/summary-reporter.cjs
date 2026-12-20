// Public report: only static scenario names, IDs, timings and outcomes.
// Do not copy Playwright actions, snippets, form values, errors or attachments.
const fs = require('node:fs');
const path = require('node:path');
const groups = {
  'AC-01': 'Accounts and access control', 'AC-02': 'Ratings and reviews',
  'AC-03': 'Personal lists', 'AC-04': 'Movie catalog', 'AC-05': 'Recommendations',
  'FR-06': 'Administrator passwords', BUG: 'Defect regression tests'
};
const states = { expected:'Passed', unexpected:'Failed', flaky:'Flaky', skipped:'Skipped' };
const escape = s => String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
const seconds = ms => (ms/1000).toFixed(2) + ' s';

module.exports = class SummaryReporter {
  onBegin(config, suite) { this.suite = suite; }
  onEnd(result) {
    const rows = this.suite.allTests().map(t => {
      const match = /^((?:AC|FR)-\d+\.\d+|BUG-\d+) — (.+)$/.exec(t.title);
      const id = match?.[1] || '?';
      const group = id.startsWith('BUG-') ? 'BUG' : id.split('.')[0];
      const outcome = t.outcome();
      const state = outcome === 'expected' && t.expectedStatus !== 'passed' ? 'Expected failure' : states[outcome];
      return {id, group, state, title:match?.[2] || 'Unrecognized scenario',
        duration:t.results.reduce((n,r) => n + r.duration,0)};
    });
    const expected = Number(process.env.MM_EXPECTED_TESTS || rows.length);
    const complete = rows.length === expected && new Set(rows.map(r=>r.id)).size === expected &&
      rows.every(r=>Object.hasOwn(groups,r.group));
    const passed = rows.filter(r=>r.state==='Passed').length;
    const ok = complete && passed===expected && result.status==='passed';
    const stats = Object.values(states).map(label =>
      '<div><b>'+rows.filter(r=>r.state===label).length+'</b>'+label+'</div>').join('');
    const sections = Object.entries(groups).map(([key,title]) => {
      const items = rows.filter(r=>r.group===key).sort((a,b)=>a.id.localeCompare(b.id,'en',{numeric:true}));
      if (!items.length) return '';
      return '<section><h2>'+key+'　'+title+' <small>'+items.length+'</small></h2>'+
        items.map(r=>'<div class="row"><code>'+escape(r.id)+'</code><span>'+escape(r.title)+'</span><time>'+
          (r.state==='Skipped'?'—':seconds(r.duration))+'</time><strong class="'+(r.state==='Passed'?'good':'check')+'">'+
          escape(r.state)+'</strong></div>').join('')+
        (key==='AC-01' && !items.some(i=>i.id==='AC-01.23') ?
          '<p>AC-01.23 is reserved for a separate database check. It is not counted as a skipped test.</p>':'')+'</section>';
    }).join('');
    const html = `<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1"><title>MovieMatch · Functional tests</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f1f5f8;color:#193449;font:16px/1.45 Arial,sans-serif}
main{max-width:1020px;margin:auto;padding:3vw}header{background:#102e47;color:white;padding:26px;border-radius:12px}
h1{font-size:25px;margin:0 0 8px}header b{font-size:26px;display:block;color:#a6f1dc}
.stats{display:grid;grid-template-columns:repeat(4,1fr);margin-top:22px}
section{margin-top:20px;background:white;border-radius:10px;overflow:hidden;border:1px solid #d6e2eb}
h2{font-size:17px;margin:0;background:#e2eef2;padding:13px 18px}small{float:right}
.row{display:grid;grid-template-columns:94px 1fr 76px 95px;align-items:center;padding:12px 18px;border-top:1px solid #e4ecf1;gap:8px}
strong,time{text-align:right;font-size:14px}time{font-variant-numeric:tabular-nums;color:#486075}
code,.good{color:#006550;font-weight:bold}.check{color:#a03917}p{padding:0 18px;color:#42576a;font-size:14px}
input{margin-top:16px;border:1px solid #aebfcb;padding:12px;width:100%;border-radius:8px;font:inherit}
[hidden]{display:none!important}@media(max-width:640px){.row{grid-template-columns:1fr 1fr}.row span{grid-row:2;grid-column:1/3}time{text-align:left}.stats{grid-template-columns:1fr 1fr}}
@media print{input{display:none}header{color:#193449;background:white}header b{color:#006550}.row{break-inside:avoid;padding:6px}h2{break-after:avoid}section{overflow:visible}}
</style><main><header><h1>MovieMatch · Functional tests</h1>
${new Date(result.startTime).toISOString().slice(0,19).replace('T',' ')} UTC · ${seconds(result.duration)} · ${rows.length} / ${expected} tests reported
<div class="stats">${stats}</div></header>
${ok?'':'<p class="check">'+(complete?'Review the run before publishing.':'Incomplete report or duplicate test IDs. Check the original results.')+'</p>'}
<input type="search" aria-label="Filter tests" placeholder="Search by ID, title or status">
${sections}${rows.some(r=>r.id==='AC-01.24')?'<p>BUG-02 is covered by FR-06.01–05. BUG-04 is covered by AC-01.24.</p>':''}
</main><script>
const search=document.querySelector('input');
function filter(q){for(const section of document.querySelectorAll('section')){
 let visible=false;
 for(const row of section.querySelectorAll('.row')){
   row.hidden=!row.textContent.toLowerCase().includes(q);
   if(!row.hidden) visible=true;
 }
 section.hidden=!visible;
}}
search.oninput=()=>filter(search.value.toLowerCase().trim());
window.onbeforeprint=()=>filter('');
window.onafterprint=()=>search.oninput();
</script></html>`;
    const dest = process.env.MM_SUMMARY_PATH || path.resolve('playwright-report/summary.html');
    fs.mkdirSync(path.dirname(dest),{recursive:true});
    fs.writeFileSync(dest,html);
    if (!ok) return {status:'failed'};
  }
};
