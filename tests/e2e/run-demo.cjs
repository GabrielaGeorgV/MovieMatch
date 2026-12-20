const {spawnSync} = require('node:child_process');
const {randomUUID, randomBytes} = require('node:crypto');
const path = require('node:path');
const fs = require('node:fs');
const root = path.resolve(__dirname,'../..');
const cli = require.resolve('@playwright/test/cli');
const args = process.argv.slice(2);
if (args.some(a => !['--list','--headed','--recommendations'].includes(a))) throw Error('Use --list or --headed or no arguments');
const list = args.includes('--list');
const onlyRecs = args.includes('--recommendations');
const groups = onlyRecs ? {Recommendations:5} : {Accounts:19, Roles:4, BUG04:1, Feedback:10, Catalog:8, Recommendations:5, FirstLogin:5, PasswordChange:3, BUG03:1};
const dir = path.join(__dirname,'test-results','demo-' + randomUUID());
const blobs = path.join(dir,'reports');
function run(cmd, params, cwd, env) {
  const r = spawnSync(cmd, params, {cwd, env, stdio:'inherit'});
  if (r.error) throw r.error;
  if (r.signal) throw Error(r.signal);
  return r.status ?? 1;
}
const pw = (params, env) => run(process.execPath,[cli,...params],__dirname,env);
if (!list) {
  if(process.platform !== 'win32') throw Error('Windows and SQL Server LocalDB required.');
  if(run('dotnet',['build','MovieMatch.Web'],root,process.env)) process.exit(1);
  fs.mkdirSync(blobs,{recursive:true});
}
let failed = false;
let reports = 0;
for (const [group, count] of Object.entries(groups)) {
  console.log('\n=== ' + group + ' (' + count + ') ===');
  const db = 'MovieMatch_' + (group === 'Roles' ? 'ROLES' : 'DEMO') + '_' + randomUUID().replaceAll('-','');
  const connection = 'Server=(localdb)\\MSSQLLocalDB;Database=' + db + ';Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True';
  const secret = () => 'Qa9!' + randomBytes(24).toString('hex');
  const temporary = secret();
  const env = {...process.env, MM_DEMO_GROUP:group, MM_DEMO_DIR:dir, MM_DEMO_VISIBLE:args.includes('--headed')?'1':'0',
    ConnectionStrings__DefaultConnection:connection, AdminAccount__Email:'admin@example.test',
    AdminAccount__TemporaryPassword:temporary,
    MOVIEMATCH_FR06_PASSWORD:temporary, MOVIEMATCH_FR06_NEW:secret(), MOVIEMATCH_FR06_ISOLATED:'1',
    MOVIEMATCH_ROLES_PASSWORD:temporary, MOVIEMATCH_ROLES_NEW:secret(), MOVIEMATCH_ROLES_ISOLATED:'1',
    MOVIEMATCH_FEEDBACK_ISOLATED:'1', MOVIEMATCH_CATALOG_ISOLATED:'1', MOVIEMATCH_FR01_ISOLATED:'1'};
  if(!list) {
    console.log('New LocalDB database (retained):',db);
    if(run('dotnet',['ef','database','update','--project','MovieMatch.Data','--startup-project','MovieMatch.Web','--context','ApplicationDbContext','--connection',connection,'--no-build'],root,
      {...env,Logging__LogLevel__Default:'Warning','Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command':'Warning'})){
      console.error('Migration failed, missing group:',group);
      failed = true;
      continue;
    }
  }
  if(pw(['test','--config=playwright.demo.config.js',...(list?['--list','--reporter=list']:[])],env)) failed = true;
  if (!list) {
    const file = path.join(dir,group,'result.zip');
    if(fs.existsSync(file)) { fs.copyFileSync(file,path.join(blobs,group+'.zip')); reports++; }
    else { failed=true; console.error('Missing report:',group); }
  }
}
if(!list) {
  console.log('Reports collected:', reports, '/', Object.keys(groups).length, 'Expected tests:', Object.values(groups).reduce((a,b)=>a+b,0));
  const report = path.join(__dirname,'playwright-report',onlyRecs ? 'recommendations' : 'demo');
  if (!reports) throw Error('No reports collected.');
  const summary = report + '-summary.html';
  const latest = path.join(dir,'summary.html');
  const env = {...process.env, PLAYWRIGHT_HTML_OPEN:'never', PLAYWRIGHT_HTML_OUTPUT_DIR:report,
    PLAYWRIGHT_HTML_TITLE:'MovieMatch · Functional tests', MM_SUMMARY_PATH:latest,
    MM_EXPECTED_TESTS:String(Object.values(groups).reduce((a,b)=>a+b,0))};
  const merged = pw(['merge-reports','--reporter=html,./summary-reporter.cjs',blobs],env);
  if (!fs.existsSync(latest)) throw Error('Summary not generated. Do not use a previous report.');
  fs.copyFileSync(latest, summary);
  if (merged || reports !== Object.keys(groups).length) failed = true;
  if (failed) console.error('Check failed or missing groups before sharing the report.');
  console.log('Summary:', summary);
  console.log('Technical report (private): npx.cmd playwright show-report playwright-report/' + path.basename(report));
}
process.exitCode = failed ? 1 : 0;
