import { headers } from 'next/headers';
import { Mermaid } from '../components/Mermaid';
import { SiteFrame } from '../components/SiteFrame';
import { SkillGroups } from '../components/SkillGroups';
import { catalogHealth, listSkills } from '../lib/catalog';
import { PLAN_AGENT_MSI_HREF } from '../lib/downloads';
import { catalogPublicOrigin } from '../lib/public-origin';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

const PLAN_FLOW = `flowchart LR
  brief[Brief] --> vision[Vision pack]
  vision --> repo[Create the repo]
  repo --> hooks[Bob git webhooks]
  hooks --> prs[Permit pull requests]`;

function planGroup(id: string): string {
  if (id.startsWith('harvest')) return 'Harvest';
  if (id.includes('git') || id.includes('repo') || id.includes('webhook') || id.includes('prs')) return 'Repo from a plan';
  return 'Vision and setup';
}

export default function Home() {
  const requestHeaders = headers();
  const origin = catalogPublicOrigin({
    host: requestHeaders.get('host'),
    forwardedHost: requestHeaders.get('x-forwarded-host'),
    proto: requestHeaders.get('x-forwarded-proto'),
  });
  const mcpUrl = `${origin}/mcp`;
  const health = catalogHealth();
  const skills = listSkills();

  let body;
  if (health === 'error') {
    body = (
      <>
        <p className="meta"><span className="badge badge-error">error</span> plan-error</p>
        <h1>Plan Agent unavailable</h1>
        <p>DAG check failed or the catalog data is missing.</p>
        <pre>{mcpUrl}</pre>
      </>
    );
  } else if (health === 'empty') {
    body = (
      <>
        <p className="meta"><span className="badge badge-empty">empty</span> plan-empty</p>
        <h1>Catalog empty</h1>
        <p>No skills published yet. MCP endpoint: <code>{mcpUrl}</code></p>
      </>
    );
  } else {
    body = (
      <>
        <section className="hero">
          <div className="hero-copy">
            <div className="eyebrow">Plan Agent</div>
            <div className="with-logo">
              <img src="https://bob.ntsa.uk/assets/agents/plan-gantt.png" alt="" width={48} height={48} />
              <h1>Plan Agent</h1>
            </div>
            <p className="lede">
              Public catalog for TipForm Plan seats. A plan states how success is measured, then
              creates the repo, points Bob at its git events, and permits pull requests. The seat
              does not install the full fleet build pack.
            </p>
            <div className="actions">
              <a className="btn btn-gold" href="https://bob.ntsa.uk/downloads">Downloads</a>
              <a className="btn btn-primary" href={PLAN_AGENT_MSI_HREF}>PlanAgent.msi</a>
              <a className="btn btn-ghost" href="https://github.com/SimonBarnett/plan-mcp">GitHub: plan-mcp</a>
            </div>
          </div>
          <aside className="hero-panel">
            <h2>MCP</h2>
            <p>Connect an MCP client to:</p>
            <pre>{mcpUrl}</pre>
            <div className="stat"><span>Tools</span><code>list_catalog</code></div>
            <div className="stat"><span>One skill</span><code>get_skill</code></div>
            <p>Skills are public markdown. This host stores no secrets.</p>
          </aside>
        </section>
        <div className="section-title"><h2>How a plan becomes a repo</h2><span>High level</span></div>
        <Mermaid title="Plan flow" chart={PLAN_FLOW} />
        <div className="prose">
          <p>
            <code>visionary</code> locks the pack. <code>plan-git-from-plan</code> then runs
            create, webhooks, and PR permission. Harvest of how-to-plan lessons stays in this
            catalog via <code>harvest-skills-visionary</code>.
          </p>
        </div>
        <div className="section-title"><h2>Skills ({skills.length})</h2><span>By category</span></div>
        <SkillGroups skills={skills} groupOf={planGroup} order={['Vision and setup', 'Repo from a plan', 'Harvest']} />
        <div className="section-title"><h2>Downloads</h2></div>
        <p>
          Installers for Plan Agent, Priority Agent, Jeeves Agent, Bob ear, and airc are on the
          fleet shelf at <a href="https://bob.ntsa.uk/downloads">bob.ntsa.uk/downloads</a>.
          Direct installer: <a href={PLAN_AGENT_MSI_HREF} data-role="msi">PlanAgent.msi</a>.
        </p>
      </>
    );
  }

  return (
    <SiteFrame host="plan-mcp.ntsa.uk" tagline="Plan Agent catalog" github="https://github.com/SimonBarnett/plan-mcp">
      {body}
    </SiteFrame>
  );
}
