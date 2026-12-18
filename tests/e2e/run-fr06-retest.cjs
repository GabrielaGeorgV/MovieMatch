// Run from tests/e2e after building MovieMatch.Web. A new LocalDB database is retained.
const { randomUUID, randomBytes } = require('node:crypto');
const { spawnSync } = require('node:child_process');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const database = 'MovieMatch_FR06_' + randomUUID().replaceAll('-', '');
const connection = 'Server=(localdb)\\MSSQLLocalDB;Database=' + database +
  ';Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True';
const secret = () => 'Qa9!' + randomBytes(24).toString('hex');
const temporary = secret();
const env = {
  ...process.env,
  ConnectionStrings__DefaultConnection: connection,
  AdminAccount__Email: 'admin@example.test',
  AdminAccount__TemporaryPassword: temporary,
  MOVIEMATCH_FR06_ISOLATED: '1',
  MOVIEMATCH_FR06_PASSWORD: temporary,
  MOVIEMATCH_FR06_NEW: secret(),
};
function run(command, args, cwd) {
  const result = spawnSync(command, args, { cwd, env, stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}
if (process.platform !== 'win32') throw new Error('Windows with SQL Server LocalDB required.');
const cli = require.resolve('@playwright/test/cli');
console.log('New isolated database (retained after this run):', database);
run('dotnet', ['ef', 'database', 'update', '--project', 'MovieMatch.Data', '--startup-project',
  'MovieMatch.Web', '--context', 'ApplicationDbContext', '--connection', connection, '--no-build'], root);
run(process.execPath, [cli, 'test', '--config=playwright.fr06-retest.config.js'], __dirname);
