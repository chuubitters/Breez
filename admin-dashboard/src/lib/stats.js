// =====================================================================
// โหลดผลการเล่นทั้งหมดในช่วงเวลา แล้วคำนวณตัวเลขที่ใช้ปรับปรุงเกม
// ทุกหน้าที่ใช้สถิติการเล่นใช้ข้อมูลชุดเดียวกัน (ตัวเลขตรงกันทุกหน้า)
// เกณฑ์ของ "ข้อสังเกต" ปรับได้ที่ THRESHOLDS ด้านล่าง
// =====================================================================
import { rpc } from './supabase'

export const MODES = ['Power Release', 'Breathe & Focus', 'Calm Flow', 'Soundscape', 'Quick Session']

const PAGE = 1000
const MAX_ROWS = 8000

let useV2 = true
async function fetchPage(days, offset) {
  const args = { p_mode: null, p_days: days, p_search: null, p_user_id: null, p_limit: PAGE, p_offset: offset }
  if (useV2) {
    try { return await rpc('dashboard_play_sessions_v2', args) ?? [] }
    catch (e) { if (!/dashboard_play_sessions_v2|schema cache|does not exist/i.test(e.message)) throw e; useV2 = false }
  }
  return await rpc('dashboard_play_sessions', args) ?? []
}

const cache = new Map()

/** ผลการเล่นของช่วงนี้ + ช่วงก่อนหน้า (ยาวเท่ากัน) สำหรับเทียบ */
export async function loadSessions(days, { force = false } = {}) {
  const key = String(days)
  if (!force && cache.has(key)) return cache.get(key)
  const span = days ? days * 2 : null
  const rows = []
  for (let offset = 0; offset < MAX_ROWS; offset += PAGE) {
    const page = await fetchPage(span, offset)
    rows.push(...page)
    if (page.length < PAGE) break
  }
  const cut = days ? Date.now() - days * 864e5 : -Infinity
  const result = {
    cur: rows.filter(r => new Date(r.played_at).getTime() >= cut),
    prev: days ? rows.filter(r => new Date(r.played_at).getTime() < cut) : [],
    truncated: rows.length >= MAX_ROWS,
  }
  cache.set(key, result)
  return result
}

export function clearSessionCache() { cache.clear() }

// ---------- ตัวช่วย ----------
const avg = a => (a.length ? a.reduce((x, y) => x + y, 0) / a.length : 0)
export const median = a => {
  if (!a.length) return 0
  const s = [...a].sort((x, y) => x - y)
  const m = Math.floor(s.length / 2)
  return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2
}
const pctOf = (n, d) => (d ? Math.round((n / d) * 100) : 0)
const bkkDay = ts => new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Bangkok' }).format(new Date(ts))

/** จัดกลุ่มเป็นช่วง: buckets = [{label, test(v)}] */
function histogram(values, buckets) {
  const out = buckets.map(b => ({ label: b.label, value: 0 }))
  for (const v of values) {
    const i = buckets.findIndex(b => b.test(v))
    if (i >= 0) out[i].value++
  }
  return out
}

// ---------- ภาพรวม ----------
export function summarize(rows) {
  const users = new Map()
  for (const r of rows) {
    if (!users.has(r.user_id)) users.set(r.user_id, new Set())
    users.get(r.user_id).add(bkkDay(r.played_at))
  }
  const durations = rows.map(r => r.duration || 0)
  const returning = [...users.values()].filter(d => d.size >= 2).length
  return {
    sessions: rows.length,
    players: users.size,
    minutes: durations.reduce((a, b) => a + b, 0) / 60,
    avgDuration: avg(durations),
    medianDuration: median(durations),
    returning,
    returningPct: pctOf(returning, users.size),
    perPlayer: users.size ? rows.length / users.size : 0,
    activeDays: new Set(rows.map(r => bkkDay(r.played_at))).size,
  }
}

export function changePct(cur, prev) {
  if (!prev) return null
  return Math.round(((cur - prev) / prev) * 100)
}

/** จำนวนครั้งต่อวัน แยกโหมด (ล่าสุด n วัน) */
export function dailyByMode(rows, days) {
  const n = Math.min(days || 30, 60)
  const out = []
  const index = new Map()
  for (let i = n - 1; i >= 0; i--) {
    const key = bkkDay(Date.now() - i * 864e5)
    const d = { day: key, total: 0 }
    for (const m of MODES) d[m] = 0
    index.set(key, d)
    out.push(d)
  }
  for (const r of rows) {
    const d = index.get(bkkDay(r.played_at))
    if (d && d[r.mode] !== undefined) { d[r.mode]++; d.total++ }
  }
  return out
}

export function modeTable(rows) {
  const total = rows.length
  return MODES.map(mode => {
    const rs = rows.filter(r => r.mode === mode)
    return {
      mode,
      sessions: rs.length,
      players: new Set(rs.map(r => r.user_id)).size,
      avgDuration: avg(rs.map(r => r.duration || 0)),
      share: pctOf(rs.length, total),
      last: rs.reduce((a, r) => (!a || r.played_at > a ? r.played_at : a), null),
    }
  })
}

// ---------- รายละเอียดแต่ละโหมด ----------
export function modeDetail(mode, all) {
  const rs = all.filter(r => r.mode === mode)
  const durations = rs.map(r => r.duration || 0)
  const base = {
    sessions: rs.length,
    players: new Set(rs.map(r => r.user_id)).size,
    avgDuration: avg(durations),
    medianDuration: median(durations),
    metrics: [],
    charts: [],
  }
  if (!rs.length) return base

  if (mode === 'Power Release') {
    const g = rs.filter(r => r.balloons_total != null)
    const done = g.filter(r => r.balloons_total > 0 && r.balloons_popped >= r.balloons_total)
    const maxTotal = Math.max(1, ...g.map(r => r.balloons_total))
    base.completionPct = pctOf(done.length, g.length)
    base.metrics = [
      { label: 'อัตราการเป่าครบทุกลูก', value: `${base.completionPct}%`, hint: `${done.length} จาก ${g.length} ครั้ง`, how: 'จำนวนครั้งที่ลูกโป่งที่เป่าแตก = ลูกโป่งทั้งหมดในรอบ ÷ จำนวนครั้งที่เล่นทั้งหมด × 100' },
      { label: 'ลูกโป่งที่เป่าแตก (เฉลี่ย)', how: 'ค่าเฉลี่ยของจำนวนลูกโป่งที่เป่าแตกต่อครั้ง / ค่าเฉลี่ยของจำนวนลูกโป่งทั้งหมดต่อครั้ง', value: `${avg(g.map(r => r.balloons_popped)).toFixed(1)} / ${avg(g.map(r => r.balloons_total)).toFixed(1)}` },
      { label: 'เวลาเฉลี่ยที่ใช้จนเป่าครบ', how: 'ค่าเฉลี่ยของระยะเวลาเล่น เฉพาะครั้งที่เป่าแตกครบทุกลูก', value: done.length ? secText(avg(done.map(r => r.duration))) : '—' },
      { label: 'คะแนนเฉลี่ย', value: avg(rs.map(r => r.score || 0)).toFixed(1), how: 'ผลรวมคะแนนทุกครั้ง ÷ จำนวนครั้งที่เล่น' },
    ]
    base.charts = [{
      title: 'จำนวนลูกโป่งที่เป่าแตกต่อครั้ง',
      how: 'นับจำนวนครั้งที่เล่น แยกตามจำนวนลูกโป่งที่เป่าแตกในครั้งนั้น',
      note: 'หากส่วนใหญ่อยู่ฝั่งจำนวนน้อย แสดงว่าเกมอาจยากเกินไปหรือเวลาไม่เพียงพอ',
      data: histogram(g.map(r => r.balloons_popped), Array.from({ length: maxTotal + 1 }, (_, i) => ({ label: `${i} ลูก`, test: v => v === i }))),
    }]
  }

  if (mode === 'Breathe & Focus') {
    // ผึ้งเก็บดอกไม้: obstacles_avoided = จำนวนดอกไม้ที่เก็บได้, score = คะแนน (ชมพู 10 · เหลือง 20 · โคลเวอร์ 50)
    const fl = rs.map(r => r.obstacles_avoided ?? 0)
    const sc = rs.map(r => r.score || 0)
    base.metrics = [
      { label: 'ดอกไม้ที่เก็บได้ (เฉลี่ย / มัธยฐาน)', how: 'ค่าเฉลี่ยและค่ากลาง (มัธยฐาน) ของจำนวนดอกไม้ที่เก็บได้ในแต่ละครั้ง', value: `${avg(fl).toFixed(1)} / ${median(fl)}` },
      { label: 'เก็บได้มากที่สุด', how: 'จำนวนดอกไม้สูงสุดที่เก็บได้ในครั้งเดียว ในช่วงเวลาที่เลือก', value: `${Math.max(...fl)} ดอก` },
      { label: 'คะแนนเฉลี่ย', value: avg(sc).toFixed(0), how: 'ผลรวมคะแนนทุกครั้ง ÷ จำนวนครั้งที่เล่น (ชมพู 10 · เหลือง 20 · โคลเวอร์ 50 คะแนน)' },
      { label: 'คะแนนเฉลี่ยต่อดอก', value: avg(fl) ? (avg(sc) / avg(fl)).toFixed(1) : '—', hint: 'ยิ่งสูง แสดงว่าเก็บโคลเวอร์และดอกสีเหลืองได้มาก', how: 'คะแนนเฉลี่ย ÷ จำนวนดอกไม้ที่เก็บได้เฉลี่ย (ค่าต่ำสุด 10 = เก็บแต่ดอกชมพู)' },
    ]
    base.charts = [
      {
        title: 'จำนวนดอกไม้ที่เก็บได้ต่อครั้ง',
        how: 'นับจำนวนครั้งที่เล่น แยกตามจำนวนดอกไม้ที่เก็บได้ในครั้งนั้น',
        note: 'หากส่วนใหญ่เก็บได้น้อย ควรพิจารณาลดความเร็วของดอกไม้หรือเพิ่มจำนวนดอก',
        data: histogram(fl, [
          { label: '0–5', test: v => v <= 5 }, { label: '6–10', test: v => v >= 6 && v <= 10 },
          { label: '11–20', test: v => v >= 11 && v <= 20 }, { label: '21–30', test: v => v >= 21 && v <= 30 },
          { label: '31+', test: v => v >= 31 },
        ]),
      },
      {
        title: 'คะแนนต่อครั้ง',
        how: 'นับจำนวนครั้งที่เล่น แยกตามช่วงคะแนนที่ได้ในครั้งนั้น',
        data: histogram(sc, [
          { label: '0–100', test: v => v <= 100 }, { label: '101–200', test: v => v > 100 && v <= 200 },
          { label: '201–400', test: v => v > 200 && v <= 400 }, { label: '401–600', test: v => v > 400 && v <= 600 },
          { label: '600+', test: v => v > 600 },
        ]),
      },
    ]
  }

  if (mode === 'Calm Flow') {
    const g = rs.filter(r => r.flowers_grown != null && r.flowers_grown >= 0)
    const full = g.filter(r => (r.largest_flower_pct ?? 0) >= 100)
    const exhale = g.map(r => (r.longest_exhale_ms ?? 0) / 1000)
    base.fullBloomPct = pctOf(full.length, g.length)
    base.metrics = [
      { label: 'จำนวนดอกไม้ต่อครั้ง (เฉลี่ย)', how: 'ผลรวมจำนวนดอกไม้ที่ปลูกได้ ÷ จำนวนครั้งที่เล่น', value: avg(g.map(r => r.flowers_grown)).toFixed(1) },
      { label: 'มีดอกไม้บานเต็ม 100% อย่างน้อย 1 ดอก', value: `${base.fullBloomPct}%`, hint: `${full.length} จาก ${g.length} ครั้ง`, how: 'จำนวนครั้งที่ดอกใหญ่ที่สุดบาน 100% ÷ จำนวนครั้งที่เล่นทั้งหมด × 100' },
      { label: 'หายใจออกนานที่สุด (เฉลี่ย)', how: 'ในแต่ละครั้งเก็บช่วงหายใจออกที่นานที่สุดไว้ แล้วนำมาหาค่าเฉลี่ย', value: `${avg(exhale).toFixed(1)} วินาที` },
      { label: 'ไม่มีดอกไม้บานเลย', how: 'จำนวนครั้งที่ไม่มีดอกไม้บานเลย ÷ จำนวนครั้งที่เล่นทั้งหมด × 100', value: `${pctOf(g.filter(r => r.flowers_grown === 0).length, g.length)}%` },
    ]
    base.charts = [
      {
        title: 'หายใจออกนานที่สุดในแต่ละครั้ง',
        how: 'นับจำนวนครั้งที่เล่น แยกตามช่วงหายใจออกที่นานที่สุดของครั้งนั้น (วินาที)',
        note: 'ใช้ประกอบการกำหนดระยะเวลาหายใจออกที่ทำให้ดอกไม้บานเต็ม',
        data: histogram(exhale, [
          { label: '< 2 วินาที', test: v => v < 2 }, { label: '2–4 วินาที', test: v => v >= 2 && v < 4 },
          { label: '4–6 วินาที', test: v => v >= 4 && v < 6 }, { label: '6–8 วินาที', test: v => v >= 6 && v < 8 },
          { label: '8+ วินาที', test: v => v >= 8 },
        ]),
      },
      {
        title: 'ระยะเวลาที่ฝึกจริง',
        how: 'นับจำนวนครั้งที่เล่น แยกตามระยะเวลาตั้งแต่เริ่มจนจบในครั้งนั้น',
        data: histogram(durations, [
          { label: '< 1 นาที', test: v => v < 55 }, { label: '≈ 1 นาที', test: v => v >= 55 && v < 100 },
          { label: '≈ 2 นาที', test: v => v >= 100 && v < 160 }, { label: '≈ 3 นาที+', test: v => v >= 160 },
        ]),
      },
    ]
  }

  if (mode === 'Soundscape') {
    const scenes = new Map()
    for (const r of rs) {
      const k = r.scene || 'ไม่ระบุฉาก'
      if (!scenes.has(k)) scenes.set(k, [])
      scenes.get(k).push(r)
    }
    const early = rs.filter(r => (r.duration || 0) < 60)
    base.earlyPct = pctOf(early.length, rs.length)
    base.metrics = [
      { label: 'ออกก่อนครบ 1 นาที', value: `${base.earlyPct}%`, hint: `${early.length} ครั้ง`, how: 'จำนวนครั้งที่ฝึกไม่ถึง 60 วินาที ÷ จำนวนครั้งทั้งหมด × 100' },
      { label: 'รอบหายใจต่อครั้ง (เฉลี่ย)', how: 'ค่าเฉลี่ยจำนวนรอบหายใจเข้า 5 วินาที–ออก 5 วินาทีที่ทำครบในแต่ละครั้ง', value: avg(rs.map(r => Math.max(0, r.breath_cycles ?? 0))).toFixed(1) },
      { label: 'เวลาหายใจออกต่อครั้ง (เฉลี่ย)', how: 'ค่าเฉลี่ยของเวลารวมที่ไมโครโฟนตรวจจับการหายใจออกได้ในแต่ละครั้ง', value: `${(avg(rs.map(r => Math.max(0, r.exhale_ms ?? 0))) / 1000).toFixed(1)} วินาที` },
      { label: 'เวลาต่อครั้ง (มัธยฐาน)', value: secText(base.medianDuration), how: 'เรียงระยะเวลาการฝึกทุกครั้งแล้วเลือกค่าตรงกลาง (ไม่ถูกดึงด้วยครั้งที่นานหรือสั้นผิดปกติ)' },
    ]
    base.charts = [
      {
        title: 'จำนวนครั้งแยกตามฉาก', type: 'donut',
        how: 'นับจำนวนครั้งที่ฝึกในแต่ละฉาก ÷ จำนวนครั้งทั้งหมดของ Soundscape',
        data: [...scenes.entries()].sort((a, b) => b[1].length - a[1].length)
          .map(([k, v]) => ({ label: k, value: v.length, extra: `เฉลี่ย ${secText(avg(v.map(r => r.duration || 0)))}` })),
      },
      { title: 'ระยะเวลาที่ฝึกต่อครั้ง', how: 'นับจำนวนครั้งที่ฝึก แยกตามระยะเวลาตั้งแต่เริ่มจนจบในครั้งนั้น', note: 'หากส่วนใหญ่ฝึกในระยะเวลาสั้น ควรตรวจสอบว่าเสียงและภาพช่วยให้ผู้ใช้ฝึกต่อเนื่องได้หรือไม่', data: histogram(durations, secBuckets([60, 180, 300, 600])) },
    ]
  }

  if (mode === 'Quick Session') {
    const g = rs.filter(r => r.rounds != null)
    const done = g.filter(r => r.rounds >= 4)
    const blow = rs.filter(r => r.blow_pct != null).map(r => r.blow_pct)
    base.completionPct = pctOf(done.length, g.length)
    base.metrics = [
      { label: 'อัตราการฝึกครบ 4 รอบ', how: 'จำนวนครั้งที่ฝึกครบ 4 รอบ ÷ จำนวนครั้งที่ฝึกทั้งหมด × 100', value: g.length ? `${base.completionPct}%` : '—', hint: g.length ? `${done.length} จาก ${g.length} ครั้ง` : '' },
      { label: 'สัดส่วนการหายใจออกที่ตรวจจับได้ (เฉลี่ย)', value: blow.length ? `${Math.round(avg(blow))}%` : '—', hint: 'สัดส่วนเวลาที่ตรวจจับลมหายใจได้ในช่วงหายใจออก 8 วินาที', how: 'ในแต่ละครั้ง: เวลาที่ตรวจจับลมหายใจได้ ÷ เวลาหายใจออกทั้งหมด (8 วินาทีต่อรอบ) แล้วนำทุกครั้งมาหาค่าเฉลี่ย' },
      { label: 'จำนวนครั้งต่อผู้ใช้', how: 'จำนวนครั้งที่ฝึก ÷ จำนวนผู้ใช้ที่ฝึกโหมดนี้', value: (rs.length / Math.max(1, base.players)).toFixed(1) },
      { label: 'เวลาต่อครั้ง (เฉลี่ย)', value: secText(base.avgDuration), how: 'ผลรวมระยะเวลาการฝึก ÷ จำนวนครั้ง' },
    ]
    base.charts = [{
      title: 'สัดส่วนการหายใจออกที่ตรวจจับได้',
      how: 'นับจำนวนครั้งที่ฝึก แยกตามสัดส่วนเวลาที่ตรวจจับการหายใจออกได้ในครั้งนั้น',
      note: 'หากค่าต่ำ ผู้ใช้อาจยังไม่ทราบว่าต้องหายใจออกใส่ไมโครโฟน หรือไมโครโฟนอาจมีความไวไม่เพียงพอ',
      data: histogram(blow, [
        { label: '0–24%', test: v => v < 25 }, { label: '25–49%', test: v => v >= 25 && v < 50 },
        { label: '50–74%', test: v => v >= 50 && v < 75 }, { label: '75–100%', test: v => v >= 75 },
      ]),
    }]
  }
  return base
}

function secBuckets(edges) {
  const fmt = s => (s >= 60 ? `${s / 60} นาที` : `${s} วินาที`)
  const out = [{ label: `< ${fmt(edges[0])}`, test: v => v < edges[0] }]
  for (let i = 0; i < edges.length - 1; i++) {
    const a = edges[i], b = edges[i + 1]
    out.push({ label: `${fmt(a)}–${fmt(b)}`, test: v => v >= a && v < b })
  }
  out.push({ label: `${fmt(edges[edges.length - 1])}+`, test: v => v >= edges[edges.length - 1] })
  return out
}

export function secText(s) {
  s = Math.round(s || 0)
  if (s < 60) return `${s} วินาที`
  return `${Math.floor(s / 60)} นาที ${s % 60 ? (s % 60) + ' วินาที' : ''}`.trim()
}

// ---------- ข้อสังเกต (เรียงสำคัญก่อน) ----------
export const THRESHOLDS = {
  minSessions: 5,              // ต่ำกว่านี้ยังไม่สรุป
  powerCompletionLow: 40,      // % เล่นจบครบ ต่ำกว่านี้ = ยากไป
  powerCompletionHigh: 95,     // สูงกว่านี้ = ง่ายไป
  focusEarlyHigh: 40,          // % ชนใน 15 วิแรก
  calmFullBloomLow: 25,        // % บานเต็ม
  soundEarlyHigh: 50,          // % เลิกใน 1 นาที
  quickCompletionLow: 60,      // % ครบ 4 รอบ
  quickBlowLow: 40,            // % เป่าได้
  returningLow: 30,            // % กลับมาเล่นซ้ำ
}

export function findings(cur, prev) {
  const T = THRESHOLDS
  const out = []
  const s = summarize(cur), p = summarize(prev)
  if (!cur.length) return [{ level: 'info', text: 'ยังไม่มีข้อมูลการฝึกในช่วงเวลานี้' }]

  const enough = m => m.sessions >= T.minSessions
  const d = Object.fromEntries(MODES.map(m => [m, modeDetail(m, cur)]))

  const pr = d['Power Release']
  if (enough(pr) && pr.completionPct < T.powerCompletionLow)
    out.push({ level: 'warn', mode: 'Power Release', text: `ผู้ใช้เป่าครบทุกลูกเพียง ${pr.completionPct}% ซึ่งอาจยากเกินไป ควรพิจารณาลดจำนวนลูกโป่งหรือเพิ่มเวลา` })
  if (enough(pr) && pr.completionPct > T.powerCompletionHigh)
    out.push({ level: 'info', mode: 'Power Release', text: `ผู้ใช้เป่าครบทุกลูก ${pr.completionPct}% ซึ่งอาจง่ายเกินไป ควรพิจารณาเพิ่มจำนวนลูกโป่งหรือลดเวลา` })


  const cf = d['Calm Flow']
  if (enough(cf) && cf.fullBloomPct < T.calmFullBloomLow)
    out.push({ level: 'warn', mode: 'Calm Flow', text: `ดอกไม้บานเต็ม 100% เพียง ${cf.fullBloomPct}% ของการเล่นทั้งหมด ควรพิจารณาลดระยะเวลาหายใจออกที่กำหนด` })

  const ss = d['Soundscape']
  if (enough(ss) && ss.earlyPct > T.soundEarlyHigh)
    out.push({ level: 'warn', mode: 'Soundscape', text: `${ss.earlyPct}% ของผู้ใช้ออกก่อนครบ 1 นาที ผู้ใช้อาจยังไม่เข้าใจจังหวะการหายใจ หรือยังไม่รู้สึกผ่อนคลาย` })

  const qs = d['Quick Session']
  if (enough(qs) && qs.completionPct < T.quickCompletionLow)
    out.push({ level: 'warn', mode: 'Quick Session', text: `ผู้ใช้ฝึกครบ 4 รอบเพียง ${qs.completionPct}% ควรตรวจสอบว่าผู้ใช้หยุดฝึกในช่วงใด` })

  const unused = MODES.filter(m => d[m].sessions === 0)
  if (unused.length && unused.length < MODES.length)
    out.push({ level: 'info', text: `ยังไม่มีผู้ใช้ฝึกโหมด ${unused.join(', ')} ในช่วงเวลานี้` })

  if (s.players >= T.minSessions && s.returningPct < T.returningLow)
    out.push({ level: 'warn', text: `ผู้ใช้ที่กลับมาฝึกซ้ำ (มากกว่า 1 วัน) มีเพียง ${s.returningPct}%` })

  const ch = changePct(s.sessions, p.sessions)
  if (ch !== null && p.sessions >= T.minSessions && ch <= -30)
    out.push({ level: 'warn', text: `จำนวนครั้งที่ฝึกลดลง ${Math.abs(ch)}% เมื่อเทียบกับช่วงก่อนหน้า` })

  if (!out.length) out.push({ level: 'ok', text: 'ยังไม่พบประเด็นที่ต้องปรับปรุงในช่วงเวลานี้' })
  return out
}

// ---------- อารมณ์ ----------
// นับเป็น "คน": ใช้อารมณ์ล่าสุดของแต่ละคนในช่วงนั้น รวมกันได้ 100% พอดี
export const MOOD_KEYS = ['Happy', 'Lovely', 'Bored', 'Stress', 'Angry']
export const MOOD_GROUP = { Happy: 'good', Lovely: 'good', Bored: 'neutral', Stress: 'tense', Angry: 'tense' }

export function moodSummary(rows) {
  const latest = new Map()
  const records = {}
  for (const r of rows) {
    records[r.mood] = (records[r.mood] || 0) + 1
    const cur = latest.get(r.user_id)
    if (!cur || r.recorded_at > cur.recorded_at) latest.set(r.user_id, r)
  }
  const people = latest.size
  const count = {}
  for (const r of latest.values()) count[r.mood] = (count[r.mood] || 0) + 1
  const byMood = MOOD_KEYS.map(k => ({ key: k, people: count[k] || 0, pct: pctOf(count[k] || 0, people), records: records[k] || 0 }))
  const group = g => byMood.filter(m => MOOD_GROUP[m.key] === g).reduce((a, m) => a + m.people, 0)
  return {
    records: rows.length,
    people,
    byMood,
    good: group('good'), neutral: group('neutral'), tense: group('tense'),
    goodPct: pctOf(group('good'), people),
    neutralPct: pctOf(group('neutral'), people),
    tensePct: pctOf(group('tense'), people),
  }
}

// ข้อความสั้นสำหรับโพสต์ชวนคนมาฝึกหายใจ / ส่งกำลังใจ
export function moodMessages(m, periodText) {
  if (!m.people) return []
  const out = []
  if (m.tensePct > 0) out.push(`ในช่วง${periodText} ผู้ใช้ Breez ${m.tensePct}% รู้สึกเครียดหรือหงุดหงิด หากวันนี้คุณรู้สึกเหนื่อยเช่นกัน ขอเชิญพักหายใจช้า ๆ กับ Breez สัก 1 นาที`)
  if (m.goodPct > 0) out.push(`ในช่วง${periodText} ผู้ใช้ Breez ${m.goodPct}% รู้สึกดี ร่วมส่งต่อกำลังใจให้เพื่อนที่กำลังเหนื่อยกัน`)
  out.push(`ในช่วง${periodText} มีผู้ใช้ ${m.people} คนบันทึกอารมณ์กับ Breez คุณไม่ได้เหนื่อยอยู่คนเดียว มาฝึกหายใจไปด้วยกัน`)
  return out
}

// โหลดบันทึกอารมณ์ช่วงนี้ + ช่วงก่อนหน้า (RPC ให้ครั้งละไม่เกิน 500 แถว)
export async function loadMoods(days) {
  const { rpc } = await import('./supabase')
  const rows = []
  for (let off = 0; off < 5000; off += 500) {
    const page = await rpc('dashboard_moods', { p_days: days ? days * 2 : null, p_search: null, p_limit: 500, p_offset: off }) ?? []
    rows.push(...page)
    if (page.length < 500) break
  }
  const cut = days ? Date.now() - days * 864e5 : 0
  return {
    cur: rows.filter(r => new Date(r.recorded_at).getTime() >= cut),
    prev: days ? rows.filter(r => new Date(r.recorded_at).getTime() < cut) : [],
  }
}

// ---------- กราฟหน้าภาพรวม ----------
const bkkParts = iso => {
  const p = new Intl.DateTimeFormat('en-US', { timeZone: 'Asia/Bangkok', hour: 'numeric', hourCycle: 'h23', weekday: 'short' }).formatToParts(new Date(iso))
  return { hour: +p.find(x => x.type === 'hour').value % 24, wd: p.find(x => x.type === 'weekday').value }
}
// ช่วงเวลาที่คนฝึก (ชั่วโมงตามเวลาไทย)
export function byHour(rows) {
  const n = Array(24).fill(0)
  for (const r of rows) n[bkkParts(r.played_at).hour]++
  return n.map((v, h) => ({ label: String(h).padStart(2, '0'), value: v }))
}
// วันในสัปดาห์
export function byWeekday(rows) {
  const keys = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'], th = ['จ.', 'อ.', 'พ.', 'พฤ.', 'ศ.', 'ส.', 'อา.']
  const n = Object.fromEntries(keys.map(k => [k, 0]))
  for (const r of rows) n[bkkParts(r.played_at).wd]++
  return keys.map((k, i) => ({ label: th[i], value: n[k] }))
}
// ระยะเวลาต่อครั้ง
export function durationBuckets(rows) {
  const b = [['< 30 วินาที', 30], ['30–60 วินาที', 60], ['1–2 นาที', 120], ['2–5 นาที', 300], ['5 นาที+', Infinity]]
  const n = b.map(() => 0)
  for (const r of rows) n[b.findIndex(([, max]) => (r.duration || 0) < max)]++
  return b.map(([label], i) => ({ label, value: n[i] }))
}
// จำนวนครั้งที่แต่ละคนฝึก (กลุ่ม)
export function frequencyBuckets(rows) {
  const per = new Map()
  for (const r of rows) per.set(r.user_id, (per.get(r.user_id) || 0) + 1)
  const b = [['1 ครั้ง', 1, 1], ['2–5 ครั้ง', 2, 5], ['6–20 ครั้ง', 6, 20], ['มากกว่า 20 ครั้ง', 21, Infinity]]
  return b.map(([label, lo, hi]) => ({ label, value: [...per.values()].filter(v => v >= lo && v <= hi).length }))
}
// คนที่ฝึกต่อวัน (ไม่ซ้ำ)
export function dailyPlayers(rows, days) {
  const n = Math.min(days || 60, 60)
  const map = new Map()
  for (const r of rows) { const d = bkkDay(r.played_at); if (!map.has(d)) map.set(d, new Set()); map.get(d).add(r.user_id) }
  const out = []
  for (let i = n - 1; i >= 0; i--) {
    const d = bkkDay(new Date(Date.now() - i * 864e5).toISOString())
    out.push({ label: d.slice(8), day: d, value: map.get(d)?.size || 0 })
  }
  return out
}
