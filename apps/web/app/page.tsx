import type { Metadata } from 'next';

import { LandingFrame } from '../components/landing-frame';
import { ThemeModeToggle } from '../components/theme-mode-toggle';
import { NoticeBanner } from '../components/ui/notice-banner';
import styles from './landing.module.css';

export const metadata: Metadata = {
  title: 'Aura POS | The point of sale your team likes using',
  description: 'Explore the Aura POS retail workspace, its catalog, and the point-of-sale demo.'
};

const signInUrl = '/auth/login?returnTo=/sell';
const registerUrl = '/auth/register?returnTo=/sell';
const brandNames = ['Lumen Studios', 'Fern & Field', 'Northside Co.', 'Atlas Barber', 'Bloom Spa',
  'Vertex Fitness', 'The Grooming Co.', 'Halcyon Nails', 'Ridgeway Retail'];

export default async function HomePage({ searchParams }: Readonly<{
  searchParams: Promise<{ auth?: string | string[] }>;
}>) {
  const { auth } = await searchParams;
  return (
    <LandingFrame>
      <header className={styles.nav} id="nav" data-landing-navigation>
        <div className={`${styles.wrap} ${styles["nav-inner"]}`}>
          <a href="#top" className={styles.logo} aria-label="Aura POS">
            <span className={styles.mark} aria-hidden="true">A</span>Aura<span className={styles.logoSuffix}>POS</span>
          </a>
          <nav className={styles["nav-links"]} aria-label="Product">
            <a href="#features">Features</a>
            <a href="#how">How it works</a>
            <a href="#compare">Compare</a>
            <a href="#pricing">Pricing</a>
            <a href="#faq">FAQ</a>
          </nav>
          <div className={styles["nav-cta"]}>
            <ThemeModeToggle className={styles["theme-btn"]} />
            <a href={signInUrl} className={`${styles.btn} ${styles["btn-ghost"]}`}>Sign in</a>
            <a href={registerUrl} className={`${styles.btn} ${styles["btn-primary"]}`}>Sign up</a>
          </div>
        </div>
      </header>

      <main data-landing-page>
        <section className={styles.hero} id="top">
          <div className={`${styles.orb} ${styles["orb-1"]}`}></div><div className={`${styles.orb} ${styles["orb-2"]}`}></div><div className={`${styles.orb} ${styles["orb-3"]}`}></div>
          <div className={`${styles.wrap} ${styles["hero-inner"]}`}>
            {auth === 'session_ended' || auth === 'signin_failed' ? (
              <div className={styles.sessionNotice}>
                {auth === 'session_ended'
                  ? <NoticeBanner severity="warning" role="status" ariaLive="polite">Your session ended. Sign in to continue.</NoticeBanner>
                  : <NoticeBanner severity="error">We couldn&apos;t complete sign-in. Try again.</NoticeBanner>}
              </div>
            ) : null}
            <div className={`${styles.eyebrow} ${styles.reveal}`} data-landing-reveal><span className={styles.pill}>Preview</span> Sample screens, pricing, and customer stories</div>
            <h1 className={`${styles["hero-title"]} ${styles.reveal} ${styles.d1}`} data-landing-reveal>The point of sale your team<br /><span className={styles["grad-text"]}>actually likes using.</span></h1>
            <p className={`${styles["hero-sub"]} ${styles.reveal} ${styles.d2}`} data-landing-reveal>Browse products and services, register clients, and set up staff for your counter.</p>
            <div className={`${styles["hero-actions"]} ${styles.reveal} ${styles.d3}`} data-landing-reveal>
              <a href={registerUrl} className={`${styles.btn} ${styles["btn-primary"]} ${styles["btn-lg"]}`}>Create an account
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><line x1="5" y1="12" x2="19" y2="12" /><polyline points="12 5 19 12 12 19" /></svg>
              </a>
              <a href="#how" className={`${styles.btn} ${styles["btn-ghost"]} ${styles["btn-lg"]}`}>
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="10" /><polygon points="10 8 16 12 10 16 10 8" fill="currentColor" stroke="none" /></svg>
                Explore the product tour
              </a>
            </div>
            <div className={`${styles["hero-note"]} ${styles.reveal} ${styles.d4}`} data-landing-reveal>
              <span><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg>Catalog</span>
              <span><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg>Client profiles</span>
              <span><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg>Staff directory</span>
            </div>

            <div className={`${styles["mock-wrap"]} ${styles.reveal} ${styles.d5}`} data-landing-reveal>
              <div className={`${styles["float-card"]} ${styles["fc-1"]}`}>
                <div className={styles["fc-ico"]} style={{ background: "var(--success-tint)" }}>💸</div>
                <div><div className={styles["fc-lbl"]}>Today's sales</div><div className={styles["fc-val"]}>$18,420</div></div>
              </div>
              <div className={`${styles["float-card"]} ${styles["fc-2"]}`}>
                <div className={styles["fc-ico"]} style={{ background: "var(--brand-tint)" }}>⚡</div>
                <div><div className={styles["fc-lbl"]}>Avg. checkout</div><div className={styles["fc-val"]}>8.4 seconds</div></div>
                <span className={styles["live-dot"]}></span>
              </div>

              <div className={styles.mock} id="mock" data-landing-mockup>
                <div className={styles["mock-bar"]}>
                  <span className={styles.dot} style={{ background: "#ff5f57" }}></span><span className={styles.dot} style={{ background: "#febc2e" }}></span><span className={styles.dot} style={{ background: "#28c840" }}></span>
                  <span className={styles["mock-url"]}>app.aurapos.com/sell</span>
                </div>
                <div className={styles["mock-body"]}>
                  <div className={styles["mk-rail"]}>
                    <div className={styles["mk-ico"]} style={{ background: "linear-gradient(135deg,var(--brand),#a07bff)" }}></div>
                    <div className={`${styles["mk-ico"]} ${styles.on}`}></div><div className={styles["mk-ico"]}></div><div className={styles["mk-ico"]}></div><div className={styles["mk-ico"]}></div>
                  </div>
                  <div className={styles["mk-main"]}>
                    <div className={styles["mk-h"]}></div><div className={`${styles["mk-h"]} ${styles.sm}`}></div>
                    <div className={styles["mk-search"]}></div>
                    <div className={styles["mk-tabs"]}><div className={`${styles["mk-tab"]} ${styles.on}`}></div><div className={styles["mk-tab"]}></div><div className={styles["mk-tab"]}></div><div className={styles["mk-tab"]}></div></div>
                    <div className={styles["mk-grid"]}>
                      <div className={styles["mk-card"]} style={{ animationDelay: ".5s" }}><div className={styles["mk-thumb"]} style={{ background: "#e0f2fe" }}>🧴</div><div className={styles["mk-line"]} style={{ width: "80%" }}></div><div className={styles["mk-line"]} style={{ width: "52%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: ".6s" }}><div className={styles["mk-thumb"]} style={{ background: "#fce7f3" }}>💇‍♀️</div><div className={styles["mk-line"]} style={{ width: "74%" }}></div><div className={styles["mk-line"]} style={{ width: "46%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: ".7s" }}><div className={styles["mk-thumb"]} style={{ background: "#ede9fe" }}>🔁</div><div className={styles["mk-line"]} style={{ width: "86%" }}></div><div className={styles["mk-line"]} style={{ width: "40%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: ".8s" }}><div className={styles["mk-thumb"]} style={{ background: "#fef3c7" }}>🎁</div><div className={styles["mk-line"]} style={{ width: "66%" }}></div><div className={styles["mk-line"]} style={{ width: "50%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: ".9s" }}><div className={styles["mk-thumb"]} style={{ background: "#dcfce7" }}>🌿</div><div className={styles["mk-line"]} style={{ width: "78%" }}></div><div className={styles["mk-line"]} style={{ width: "44%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: "1s" }}><div className={styles["mk-thumb"]} style={{ background: "#fee2e2" }}>🔥</div><div className={styles["mk-line"]} style={{ width: "70%" }}></div><div className={styles["mk-line"]} style={{ width: "56%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: "1.1s" }}><div className={styles["mk-thumb"]} style={{ background: "#e0e7ff" }}>✨</div><div className={styles["mk-line"]} style={{ width: "82%" }}></div><div className={styles["mk-line"]} style={{ width: "42%" }}></div><div className={styles["mk-price"]}></div></div>
                      <div className={styles["mk-card"]} style={{ animationDelay: "1.2s" }}><div className={styles["mk-thumb"]} style={{ background: "#f3e8ff" }}>🪮</div><div className={styles["mk-line"]} style={{ width: "64%" }}></div><div className={styles["mk-line"]} style={{ width: "48%" }}></div><div className={styles["mk-price"]}></div></div>
                    </div>
                  </div>
                  <div className={styles["mk-tick"]}>
                    <div className={styles["mk-h"]} style={{ width: "96px" }}></div>
                    <div className={styles["mk-row"]} style={{ animationDelay: ".9s" }}><div className={styles["mk-rt"]} style={{ background: "#fce7f3" }}>💇‍♀️</div><div style={{ flex: "1" }}><div className={styles["mk-line"]} style={{ width: "88%", marginBottom: "6px" }}></div><div className={styles["mk-line"]} style={{ width: "52%", height: "6px" }}></div></div></div>
                    <div className={styles["mk-row"]} style={{ animationDelay: "1.05s" }}><div className={styles["mk-rt"]} style={{ background: "#e0f2fe" }}>🧴</div><div style={{ flex: "1" }}><div className={styles["mk-line"]} style={{ width: "74%", marginBottom: "6px" }}></div><div className={styles["mk-line"]} style={{ width: "44%", height: "6px" }}></div></div></div>
                    <div className={styles["mk-row"]} style={{ animationDelay: "1.2s" }}><div className={styles["mk-rt"]} style={{ background: "#fef3c7" }}>🎁</div><div style={{ flex: "1" }}><div className={styles["mk-line"]} style={{ width: "66%", marginBottom: "6px" }}></div><div className={styles["mk-line"]} style={{ width: "50%", height: "6px" }}></div></div></div>
                    <div className={styles["mk-total"]}>
                      <div className={styles["tip-row"]} style={{ marginBottom: "14px" }}>
                        <div className={styles.tipb}>15%</div><div className={styles.tipb}>18%</div><div className={`${styles.tipb} ${styles.on}`}>20%<small>$24</small></div><div className={styles.tipb}>25%</div>
                      </div>
                      <div className={styles["mk-charge"]}>Charge $168.40</div>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </section>

        <section className={styles.logos}>
          <div className={styles.wrap}>
            <div className={`${styles["logos-lbl"]} ${styles.reveal}`} data-landing-reveal>Sample shops in the product tour</div>
          </div>
          <div className={styles.marquee}>
            <div className={styles["marquee-track"]}>
              {[false, true].map(duplicate => (
                <div className={styles.brandSet} key={String(duplicate)} aria-hidden={duplicate || undefined}>
                  {brandNames.map(name => (
                    <div className={styles.brandmark} key={name}><span className={styles["bm-ico"]} />{name}</div>
                  ))}
                </div>
              ))}
            </div>
          </div>
        </section>

        <section className={styles["sec-pad"]}>
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>The pilot workspace</span>
              <h2>Built for busy floors</h2>
              <p>Set up the catalog and people who serve each shop.</p>
            </div>
            <div className={styles.stats}>
              <div className={`${styles.stat} ${styles.reveal}`} data-landing-reveal><div className={styles.num}>2</div><div className={styles.lbl}>Pilot catalog item types</div></div>
              <div className={`${styles.stat} ${styles.reveal} ${styles.d1}`} data-landing-reveal><div className={styles.num}>4</div><div className={styles.lbl}>Client tags</div></div>
              <div className={`${styles.stat} ${styles.reveal} ${styles.d2}`} data-landing-reveal><div className={styles.num}>8</div><div className={styles.lbl}>Profile avatar colors</div></div>
              <div className={`${styles.stat} ${styles.reveal} ${styles.d3}`} data-landing-reveal><div className={styles.num}>2</div><div className={styles.lbl}>Color modes</div></div>
            </div>
          </div>
        </section>

        <section className={`${styles["sec-pad"]} ${styles["bg-alt"]}`} id="features">
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>Design preview</span>
              <h2>One system for the whole counter</h2>
              <p>Examples from the product design, including checkout and scheduling concepts.</p>
            </div>
            <div className={styles["feat-grid"]}>
              <div className={`${styles.feat} ${styles.reveal}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#e0f2fe" }}>📦</div><h3>Sell anything</h3><p>Retail products, services, memberships, prepaid packages and gift cards — all on one ticket, with the right tax rules applied automatically.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d1}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "var(--success-tint)" }}>💚</div><h3>Tips that reach people</h3><p>Quick-tip presets or custom amounts, attributed to the staff member who earned them. Tip-out reports export straight to payroll.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d2}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#fce7f3" }}>📅</div><h3>Scheduling built in</h3><p>A day calendar per staff member. Book, drag, reassign — then send the appointment straight to the register when they walk in.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d3}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#ede9fe" }}>🔁</div><h3>Memberships & autopay</h3><p>Recurring plans, prepaid packages and contracts with automatic renewals, dunning and one-tap redemption at checkout.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d4}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#fef3c7" }}>🅿️</div><h3>Park & resume sales</h3><p>Hold a ticket the second a client steps away, start the next one, and pick right back up. Nothing is ever lost mid-sale.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d5}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#dcfce7" }}>📊</div><h3>Reports that make sense</h3><p>Daily close-out, staff performance, retail attach rate and rebooking — in plain language, on your phone, before you lock up.</p></div>
              <div className={`${styles.feat} ${styles.reveal}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#e0e7ff" }}>👥</div><h3>Client profiles</h3><p>Visit history, formulas, preferences and lifetime value on the ticket — so every stylist greets them like a regular.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d1}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#fee2e2" }}>📴</div><h3>Works offline</h3><p>Wi-Fi drops mid-rush? Aura keeps ringing sales and syncs everything the moment you're back online.</p></div>
              <div className={`${styles.feat} ${styles.reveal} ${styles.d2}`} data-landing-reveal><div className={styles["f-ico"]} style={{ background: "#f3e8ff" }}>🎨</div><h3>Yours, not ours</h3><p>Your logo on receipts, your colors in the client portal, your language on the buttons. Light and dark mode included.</p></div>
            </div>
          </div>
        </section>

        <section className={styles["sec-pad"]} id="how">
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>How it works</span>
              <h2>Fewer taps. Fewer mistakes.</h2>
              <p>Explore the checkout and scheduling concepts in the product tour.</p>
            </div>

            <div className={styles.split}>
              <div className={`${styles["s-copy"]} ${styles.reveal}`} data-landing-reveal>
                <h3>Ring up a whole visit on one ticket</h3>
                <p className={styles.lead}>A cut, a colour, a bottle of shampoo and a gift card — one ticket, one payment, correct tax on every line.</p>
                <div className={styles.checks}>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>Mixed baskets</b> — products, services, contracts and gift cards side by side.</span></div>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>Smart tax</b> — gift cards and memberships handled correctly, automatically.</span></div>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>Split payments</b> — card, cash, wallet and gift balance on the same sale.</span></div>
                </div>
                <a href="#cta" className={`${styles.btn} ${styles["btn-ghost"]}`}>Explore the workspace →</a>
              </div>
              <div className={`${styles["s-media"]} ${styles.reveal} ${styles.d2}`} data-landing-reveal>
                <div className={styles["m-top"]}><span>Current sale</span><span style={{ color: "var(--text-3)", fontWeight: "600" }}>4 items</span></div>
                <div className={styles["m-in"]}>
                  <div className={styles["t-line"]}><div className={styles["t-thumb"]} style={{ background: "#fce7f3" }}>💇‍♀️</div><div><div className={styles["t-name"]}>Women's Haircut</div><div className={styles["t-meta"]}><span className={styles["t-tag"]}>Service</span> 45 min</div></div><div className={styles["t-price"]}>$65.00</div></div>
                  <div className={styles["t-line"]}><div className={styles["t-thumb"]} style={{ background: "#e0f2fe" }}>🧴</div><div><div className={styles["t-name"]}>Repair Shampoo</div><div className={styles["t-meta"]}><span className={styles["t-tag"]}>Product</span> ×2</div></div><div className={styles["t-price"]}>$64.00</div></div>
                  <div className={styles["t-line"]}><div className={styles["t-thumb"]} style={{ background: "#ede9fe" }}>🔁</div><div><div className={styles["t-name"]}>Colour Club</div><div className={styles["t-meta"]}><span className={styles["t-tag"]}>Membership</span> monthly</div></div><div className={styles["t-price"]}>$99.00/mo</div></div>
                  <div className={styles["t-line"]} style={{ borderBottom: "none" }}><div className={styles["t-thumb"]} style={{ background: "#fef3c7" }}>🎁</div><div><div className={styles["t-name"]}>Gift Card</div><div className={styles["t-meta"]}><span className={styles["t-tag"]}>Gift</span> custom</div></div><div className={styles["t-price"]}>$50.00</div></div>
                  <div className={styles["tip-row"]}><div className={styles.tipb}>15%<small>$9.75</small></div><div className={styles.tipb}>18%<small>$11.70</small></div><div className={`${styles.tipb} ${styles.on}`}>20%<small>$13.00</small></div><div className={styles.tipb}>25%<small>$16.25</small></div></div>
                  <div className={styles["staff-chip"]}><span className={styles["sc-av"]}>AR</span>Tip goes to Ava Reid</div>
                </div>
              </div>
            </div>

            <div className={`${styles.split} ${styles.rev}`}>
              <div className={`${styles["s-copy"]} ${styles.reveal}`} data-landing-reveal>
                <h3>The book and the register, finally talking</h3>
                <p className={styles.lead}>Appointments flow into the till. When a client checks out, the service, the provider and the tip are already filled in.</p>
                <div className={styles.checks}>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>Column per staff member</b> with live availability and a now-line.</span></div>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>One-tap checkout</b> straight from the appointment block.</span></div>
                  <div className={styles.check}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><span className={styles.txt}><b>Automatic reminders</b> for upcoming appointments.</span></div>
                </div>
                <a href="#cta" className={`${styles.btn} ${styles["btn-ghost"]}`}>Explore the workspace →</a>
              </div>
              <div className={`${styles["s-media"]} ${styles.reveal} ${styles.d2}`} data-landing-reveal>
                <div className={styles["m-top"]}><span>Monday, 3 August</span><span style={{ color: "var(--text-3)", fontWeight: "600" }}>6 booked</span></div>
                <div className={styles["m-in"]} style={{ padding: "0" }}>
                  <div className={styles.cal}>
                    <div className={styles["cal-h"]} style={{ borderRight: "1px solid var(--border)" }}></div>
                    <div className={styles["cal-h"]}>Ava</div><div className={styles["cal-h"]}>Marco</div><div className={styles["cal-h"]}>Lena</div>
                    <div className={styles["cal-t"]}>9:00</div>
                    <div className={styles["cal-c"]}></div><div className={styles["cal-c"]}></div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#7c3aed1a", borderLeft: "3px solid #7c3aed", color: "#7c3aed" }}>Blowout<br /><span style={{ opacity: ".75", fontWeight: "600" }}>Priya N.</span></div></div>
                    <div className={styles["cal-t"]}>10:00</div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#db27771a", borderLeft: "3px solid #db2777", color: "#db2777" }}>Haircut<br /><span style={{ opacity: ".75", fontWeight: "600" }}>Olivia B.</span></div></div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#2563eb1a", borderLeft: "3px solid #2563eb", color: "#2563eb" }}>Full Colour<br /><span style={{ opacity: ".75", fontWeight: "600" }}>Sofia R.</span></div></div>
                    <div className={styles["cal-c"]}></div>
                    <div className={styles["cal-t"]}>11:00</div>
                    <div className={styles["cal-c"]}></div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#2563eb1a", borderLeft: "3px solid #2563eb", color: "#2563eb" }}>…</div></div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#16a34a1a", borderLeft: "3px solid #16a34a", color: "#16a34a" }}>Beard trim</div></div>
                    <div className={styles["cal-t"]}>12:00</div>
                    <div className={styles["cal-c"]}><div className={styles["cal-ev"]} style={{ background: "#db27771a", borderLeft: "3px solid #db2777", color: "#db2777" }}>Balayage<br /><span style={{ opacity: ".75", fontWeight: "600" }}>Walk-in</span></div></div>
                    <div className={styles["cal-c"]}></div><div className={styles["cal-c"]}></div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </section>

        <section className={`${styles["sec-pad"]} ${styles["bg-alt"]}`} id="compare">
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>Design comparison</span>
              <h2>Counter workflow examples</h2>
              <p>This sample table illustrates three product concepts.</p>
            </div>
            <div className={`${styles.compare} ${styles.reveal} ${styles.d1}`} data-landing-reveal>
              <table className={styles.cmp}>
                <thead>
                  <tr><th>Capability</th><th className={styles.us}>Aura</th><th style={{ textAlign: "center" }}>Example POS A</th><th style={{ textAlign: "center" }}>Example POS B</th></tr>
                </thead>
                <tbody>
                  <tr><td>Products, services, memberships & gift cards on one ticket</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}>Add-on</td><td className={styles.them}>Partial</td></tr>
                  <tr><td>Tips attributed per staff member</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}>Manual</td><td className={styles.them}><span className={styles.no}>✗</span></td></tr>
                  <tr><td>Built-in appointment calendar</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}>$49/mo</td><td className={styles.them}>Add-on</td></tr>
                  <tr><td>Park & resume unlimited sales</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}>1 at a time</td><td className={styles.them}><span className={styles.no}>✗</span></td></tr>
                  <tr><td>Offline mode with auto-sync</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}><span className={styles.no}>✗</span></td><td className={styles.them}>Read-only</td></tr>
                  <tr><td>Unlimited staff logins</td><td className={styles.us}><span className={styles.yes}>✓</span></td><td className={styles.them}>$12/user</td><td className={styles.them}>$9/user</td></tr>
                  <tr><td>Setup & data migration</td><td className={styles.us}><span className={styles.yes}>Free</span></td><td className={styles.them}>$1,500</td><td className={styles.them}>$600</td></tr>
                  <tr><td>Contract length</td><td className={styles.us}><span className={styles.yes}>None</span></td><td className={styles.them}>36 months</td><td className={styles.them}>12 months</td></tr>
                </tbody>
              </table>
            </div>
          </div>
        </section>

        <section className={styles["sec-pad"]}>
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>Fictional examples</span>
              <h2>Example customer stories</h2>
            </div>
            <div className={styles.quotes}>
              <div className={`${styles.quote} ${styles.reveal}`} data-landing-reveal>
                <div className={styles.stars}>★★★★★</div>
                <p>"We switched mid-season and I braced for chaos. <strong>Training took one shift.</strong> My newest stylist was ringing up memberships on day one without asking me a thing."</p>
                <div className={styles["q-who"]}><span className={styles["q-av"]} style={{ background: "#db2777" }}>MT</span><div><div className={styles["q-name"]}>Maya Torres</div><div className={styles["q-role"]}>Owner · Fern & Field Salon</div></div></div>
              </div>
              <div className={`${styles.quote} ${styles.reveal} ${styles.d1}`} data-landing-reveal>
                <div className={styles.stars}>★★★★★</div>
                <p>"The tip attribution alone paid for it. <strong>Payroll went from three hours to about fifteen minutes</strong>, and nobody argues about the split anymore because it's just there."</p>
                <div className={styles["q-who"]}><span className={styles["q-av"]} style={{ background: "#2563eb" }}>DO</span><div><div className={styles["q-name"]}>Daniel Okonkwo</div><div className={styles["q-role"]}>Operations · Northside Studios (6 locations)</div></div></div>
              </div>
              <div className={`${styles.quote} ${styles.reveal} ${styles.d2}`} data-landing-reveal>
                <div className={styles.stars}>★★★★★</div>
                <p>"Our internet died on a Saturday. <strong>Aura just kept going</strong> and synced everything when it came back. The old system would have cost us the whole afternoon."</p>
                <div className={styles["q-who"]}><span className={styles["q-av"]} style={{ background: "#16a34a" }}>RK</span><div><div className={styles["q-name"]}>Renata Klein</div><div className={styles["q-role"]}>Manager · The Grooming Co.</div></div></div>
              </div>
            </div>
          </div>
        </section>

        <section className={`${styles["sec-pad"]} ${styles["bg-alt"]}`} id="pricing">
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal>
              <span className={styles.kicker}>Pricing</span>
              <h2>Example pricing</h2>
              <p>These sample plans illustrate how pricing could look.</p>
            </div>
            <div className={styles.prices}>
              <div className={`${styles.price} ${styles.reveal}`} data-landing-reveal>
                <div className={styles["p-name"]}>Solo</div>
                <div className={styles["p-desc"]}>For independents and single chairs.</div>
                <div className={styles["p-amt"]}><span className={styles.cur}>$</span><span className={styles.val}>39</span><span className={styles.per}>/mo</span></div>
                <div className={styles["p-sub"]}>per location, billed monthly</div>
                <div className={styles["p-list"]}>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>1 register, unlimited logins</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Products, services & gift cards</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Tips & basic reports</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Email support</div>
                </div>
                <a href={registerUrl} className={`${styles.btn} ${styles["btn-ghost"]}`}>Create an account</a>
              </div>

              <div className={`${styles.price} ${styles.pop} ${styles.reveal} ${styles.d1}`} data-landing-reveal>
                <span className={styles["pop-tag"]}>Example plan</span>
                <div className={styles["p-name"]}>Studio</div>
                <div className={styles["p-desc"]}>For growing teams that book and sell.</div>
                <div className={styles["p-amt"]}><span className={styles.cur}>$</span><span className={styles.val}>89</span><span className={styles.per}>/mo</span></div>
                <div className={styles["p-sub"]}>per location, billed monthly</div>
                <div className={styles["p-list"]}>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><b>Everything in Solo, plus:</b></div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Appointment scheduling</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Memberships & autopay</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Tip attribution & payroll export</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Offline mode</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Priority chat support</div>
                </div>
                <a href={registerUrl} className={`${styles.btn} ${styles["btn-primary"]}`}>Create an account</a>
              </div>

              <div className={`${styles.price} ${styles.reveal} ${styles.d2}`} data-landing-reveal>
                <div className={styles["p-name"]}>Enterprise</div>
                <div className={styles["p-desc"]}>For multi-location groups and franchises.</div>
                <div className={styles["p-amt"]}><span className={styles.val} style={{ fontSize: "34px" }}>Custom</span></div>
                <div className={styles["p-sub"]}>volume pricing from 5 locations</div>
                <div className={styles["p-list"]}>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span><b>Everything in Studio, plus:</b></div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Cross-location reporting</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>SSO & granular permissions</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Open API & webhooks</div>
                  <div className={styles["p-li"]}><span className={styles.ck}><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12" /></svg></span>Dedicated success manager</div>
                </div>
                <a href="#cta" className={`${styles.btn} ${styles["btn-ghost"]}`}>Explore the workspace</a>
              </div>
            </div>
          </div>
        </section>

        <section className={styles["sec-pad"]} id="faq">
          <div className={styles.wrap}>
            <div className={`${styles["sec-head"]} ${styles.reveal}`} data-landing-reveal><span className={styles.kicker}>Questions</span><h2>Using the preview</h2></div>
            <div className={styles.faq}>
              <details className={`${styles.fq} ${styles.reveal}`} open data-landing-reveal><summary>What can I try in the demo?<svg className={styles.chev} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="6 9 12 15 18 9" /></svg></summary><div className={styles["fq-body"]}>Choose a demo account on the sign-in page. You can browse the catalog, open the Clients directory and select an item in Sell.</div></details>
              <details className={`${styles.fq} ${styles.reveal} ${styles.d1}`} data-landing-reveal><summary>How do I get access to a shop?<svg className={styles.chev} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="6 9 12 15 18 9" /></svg></summary><div className={styles["fq-body"]}>Verify your account email, then ask a shop administrator to add you through Members.</div></details>
              <details className={`${styles.fq} ${styles.reveal} ${styles.d2}`} data-landing-reveal><summary>What hardware do I need?<svg className={styles.chev} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="6 9 12 15 18 9" /></svg></summary><div className={styles["fq-body"]}>Open the preview in a desktop or mobile browser.</div></details>
              <details className={`${styles.fq} ${styles.reveal} ${styles.d3}`} data-landing-reveal><summary>Where can I update client details?<svg className={styles.chev} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="6 9 12 15 18 9" /></svg></summary><div className={styles["fq-body"]}>Open Clients to find a profile by name, email or phone. Use Edit to update the details.</div></details>
              <details className={`${styles.fq} ${styles.reveal} ${styles.d4}`} data-landing-reveal><summary>What data should I use in the demo?<svg className={styles.chev} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><polyline points="6 9 12 15 18 9" /></svg></summary><div className={styles["fq-body"]}>Use fictional data in the demo. Sample data may reset.</div></details>
            </div>
          </div>
        </section>

        <section className={styles["sec-pad"]} id="cta" style={{ paddingTop: "20px" }}>
          <div className={styles.wrap}>
            <div className={`${styles["cta-band"]} ${styles.reveal}`} data-landing-reveal>
              <h2>Your next sale could be a lot smoother</h2>
              <p>Explore the workspace and see how Aura fits your counter.</p>
              <div className={styles["cta-actions"]}>
                <a href={registerUrl} className={`${styles.btn} ${styles["btn-lg"]} ${styles["btn-white"]}`}>Create an account
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><line x1="5" y1="12" x2="19" y2="12" /><polyline points="12 5 19 12 12 19" /></svg>
                </a>
                <a href={signInUrl} className={`${styles.btn} ${styles["btn-lg"]} ${styles["btn-outline-light"]}`}>Sign in</a>
              </div>
              <div className={styles["cta-fine"]}>In demo mode, choose a profile on the sign-in page.</div>
            </div>
          </div>
        </section>
      </main>

      <footer>
        <div className={styles.wrap}>
          <div className={styles["foot-grid"]}>
            <div className={styles["foot-about"]}>
              <a href="#top" className={styles.logo}><span className={styles.mark}>A</span>Aura<span style={{ color: "var(--text-3)", fontWeight: "600" }}>POS</span></a>
              <p>The point of sale for salons, spas, studios and specialty retail. Explore the counter workflow in the demo.</p>
            </div>
            <div className={styles["foot-col"]}><h4>Product</h4><a href="#features">Features</a><a href="#how">Product tour</a><a href="#pricing">Example pricing</a></div>
            <div className={styles["foot-col"]}><h4>Account</h4><a href={signInUrl}>Sign in</a><a href={registerUrl}>Create an account</a></div>
            <div className={styles["foot-col"]}><h4>Help</h4><a href="#faq">Using the preview</a></div>
          </div>
          <div className={styles["foot-bot"]}>
            <div>© 2026 Aura POS</div>
            <div className={styles["demo-note"]}>Product preview · Sample figures</div>
          </div>
        </div>
      </footer>
    </LandingFrame>
  );
}
