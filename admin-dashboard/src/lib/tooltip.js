// กล่องคำอธิบายตอนชี้เมาส์ (ใช้ได้ทุกที่: ใส่ attribute data-tip="ข้อความ")
// แสดงแบบ fixed บนสุดของหน้า จึงไม่ถูกตัดในตารางที่เลื่อนได้ และขึ้นบรรทัดใหม่ด้วย \n ได้
export function installTooltip() {
  if (typeof document === 'undefined' || document.getElementById('breez-tip')) return
  const box = document.createElement('div')
  box.id = 'breez-tip'
  box.className = 'tooltip'
  document.body.appendChild(box)
  let current = null

  const place = el => {
    const r = el.getBoundingClientRect()
    box.style.left = '0px'; box.style.top = '0px'
    box.classList.add('on')
    const w = box.offsetWidth, h = box.offsetHeight
    let x = Math.min(Math.max(8, r.left + r.width / 2 - w / 2), window.innerWidth - w - 8)
    let y = r.bottom + 8
    if (y + h > window.innerHeight - 8) y = r.top - h - 8
    box.style.left = `${x}px`; box.style.top = `${Math.max(8, y)}px`
  }

  document.addEventListener('mouseover', e => {
    const el = e.target.closest?.('[data-tip]')
    if (!el || el === current) return
    const text = (el.getAttribute('data-tip') || '').replace(/\\n/g, '\n')
    if (!text) return
    current = el
    box.textContent = text
    place(el)
  })
  document.addEventListener('mouseout', e => {
    if (!current) return
    const to = e.relatedTarget
    if (to && current.contains(to)) return
    current = null
    box.classList.remove('on')
  })
  window.addEventListener('scroll', () => { current = null; box.classList.remove('on') }, true)
}
