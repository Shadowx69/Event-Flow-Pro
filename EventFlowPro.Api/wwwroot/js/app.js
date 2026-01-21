const api = {
  events: '/api/public/events',
  categories: '/api/public/categories',
  selfRegister: '/api/public/self-register'
};

const $ = (s, d=document)=>d.querySelector(s);
const $$ = (s, d=document)=>Array.from(d.querySelectorAll(s));

// Spinner helpers
function showSpinner(){ const el=$('#spinner'); if(el) el.classList.remove('hidden'); }
function hideSpinner(){ const el=$('#spinner'); if(el) el.classList.add('hidden'); }

function toast(msg, timeout=2200){
  const t = $('#toast'); if(!t) return;
  t.textContent = msg; t.classList.add('show');
  setTimeout(()=>t.classList.remove('show'), timeout);
}

// Intersection Observer for animations
const io = new IntersectionObserver((entries)=>{
  entries.forEach(e=>{ if(e.isIntersecting){ e.target.classList.add('visible'); io.unobserve(e.target); } });
},{ threshold: 0.2 });
$$('.fade-in-up').forEach(el=>io.observe(el));

// Populate year
$('#year') && ($('#year').textContent = new Date().getFullYear());

async function loadCategories(){
  const sel = $('#categoryFilter'); if(!sel) return;
  sel.innerHTML = '<option value="">All categories</option>';
  try{
    const res = await fetch(api.categories); const data = await res.json();
    data.forEach(c=>{ const opt = document.createElement('option'); opt.value=c.id; opt.textContent=c.name; sel.appendChild(opt); });
  }catch{ /* ignore */ }
}

async function loadEventsIntoSelect(){
  const evSel = $('#eventSelect'); if(!evSel) return;
  evSel.innerHTML = '';
  showSpinner();
  try{
    const cat = $('#categoryFilter')?.value; const url = cat? `${api.events}?categoryId=${encodeURIComponent(cat)}`: api.events;
    const res = await fetch(url); const data = await res.json();
    if(!data.length){ evSel.innerHTML = '<option value="">No active events</option>'; return; }
    data.forEach(e=>{ const opt=document.createElement('option'); opt.value=e.id; opt.textContent=`${e.title} (${new Date(e.date).toLocaleDateString()})`; evSel.appendChild(opt); });
  }catch{ evSel.innerHTML = '<option value="">Failed to load events</option>'; }
  finally{ hideSpinner(); }
}

$('#categoryFilter')?.addEventListener('change', loadEventsIntoSelect);

$('#selfGenBtn')?.addEventListener('click', async ()=>{
  const eventId = +($('#eventSelect')?.value || 0);
  const name = $('#name')?.value.trim();
  const email = $('#email')?.value.trim();
  const phone = $('#phone')?.value.trim();
  const company = $('#company')?.value.trim();
  const fmt = (document.querySelector('input[name="fmt"]:checked')?.value || 'png').toLowerCase();
  if(!eventId){ toast('Select an event'); return; }
  if(!name || !email){ toast('Name and email are required'); return; }

  showSpinner();
  try{
    const res = await fetch(api.selfRegister, { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({ eventId, name, email, phone, company, format: fmt, size: 10 }) });
    if(!res.ok){ const txt = await res.text(); toast(txt || 'Failed'); return; }
    const ct = (res.headers.get('content-type') || '').toLowerCase();
    const out = $('#qrOutput'); if(!out) return;
    if(ct.includes('image/svg')){
      const svg = await res.text(); out.innerHTML = svg;
    } else {
      const blob = await res.blob(); const url = URL.createObjectURL(blob);
      out.innerHTML = `<img src="${url}" alt="QR" style="width:220px;height:220px;border-radius:12px;border:1px solid var(--border)"/>`;
    }
    toast('QR generated');
  } catch { toast('Network error'); }
  finally { hideSpinner(); }
});

// Init
(async function(){
  await loadCategories();
  await loadEventsIntoSelect();
})();
