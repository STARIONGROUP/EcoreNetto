// Reports the outdated, deprecated and vulnerable NuGet packages in one GitHub issue. It is used by the
// nuget-reference-check workflow, which passes the output of 'dotnet list package --format json'.
//
// The text of the issue is replaced when the result changed, so that there is one issue with the current state. The issue is
// closed when there is nothing to report.

const fs = require('node:fs');

const issueTitle = 'NuGet Package Issues Detected';

const compareText = (left, right) => left.localeCompare(right, 'en');

// Combines the packages of all projects into one row per package and version
function queryPackages(result) {
  const packages = new Map();

  for (const project of result.projects) {
    const projectName = project.path.split(/[\\/]/).pop().replace(/\.csproj$/, '');

    for (const framework of project.frameworks ?? []) {
      for (const item of [...(framework.topLevelPackages ?? []), ...(framework.transitivePackages ?? [])]) {
        const key = `${item.id} ${item.resolvedVersion}`;

        if (!packages.has(key)) {
          packages.set(key, { ...item, projects: new Set() });
        }

        packages.get(key).projects.add(projectName);
      }
    }
  }

  return [...packages.keys()].sort(compareText).map(key => packages.get(key));
}

function createSection(title, column, result, describe) {
  const packages = queryPackages(result);

  if (packages.length === 0) {
    return '';
  }

  const rows = packages.map(item => `| ${item.id} | ${item.resolvedVersion} | ${describe(item)} | ${[...item.projects].sort(compareText).join(', ')} |`);

  return [`#### ${title}`, '', `| Package | Version | ${column} | Projects |`, '|---|---|---|---|', ...rows, '', ''].join('\n');
}

// Creates the text of the issue. It is empty when there is nothing to report
function createReport(outdated, deprecated, vulnerable) {
  const sections = [
    createSection('Vulnerable packages', 'Vulnerability', vulnerable, item => item.vulnerabilities.map(x => `${x.severity}: ${x.advisoryurl}`).join('<br>')),
    createSection('Deprecated packages', 'Reason', deprecated, item => (item.deprecationReasons ?? []).join(', ')),
    createSection('Outdated packages', 'Latest', outdated, item => item.latestVersion),
  ].join('');

  return sections === '' ? '' : `${sections}Packages that are used by other packages are only listed when they are deprecated or vulnerable.\n`;
}

async function run({ github, context, core }) {
  const read = name => JSON.parse(fs.readFileSync(`${name}.json`, 'utf8'));
  const report = createReport(read('outdated'), read('deprecated'), read('vulnerable'));
  const repository = { owner: context.repo.owner, repo: context.repo.repo };

  const { data: issues } = await github.rest.issues.listForRepo({ ...repository, state: 'open', creator: 'github-actions[bot]', per_page: 100 });
  const issue = issues.find(x => x.title === issueTitle);

  if (report === '') {
    core.info('There are no packages to report.');

    if (issue) {
      await github.rest.issues.update({ ...repository, issue_number: issue.number, body: 'There are no packages to report.', state: 'closed' });
    }
  } else if (!issue) {
    await github.rest.issues.create({ ...repository, title: issueTitle, body: report, labels: ['dependencies', 'maintenance'] });
  } else if ((issue.body ?? '').replaceAll('\r\n', '\n').trim() === report.trim()) {
    core.info(`The packages in issue #${issue.number} did not change.`);
  } else {
    await github.rest.issues.update({ ...repository, issue_number: issue.number, body: report });
  }
}

module.exports = { createReport, run };
