const API = {
  login: '/api/auth/login',
  stats: '/api/dashboard/stats',
  activity: '/api/dashboard/activity?take=20',
  events: '/api/events',
  categories: '/api/categories',
  attendees: '/api/attendees',
  manualCheckIn: '/api/checkins/manual'
};

const $ = (s, d=document)=>d.querySelector(s);
const $$ = (s, d=document)=>Array.from(d.querySelectorAll(s));

function toast(msg, timeout=2200){ const t=$('#toast'); t.textContent=msg; t.classList.add('show'); setTimeout(()=>t.classList.remove('show'), timeout); }

function getToken(){ return localStorage.getItem('efp_token'); }
function setToken(t){ localStorage.setItem('efp_token', t); }
function clearToken(){ localStorage.removeItem('efp_token'); }

async function afetch(url, opts={}){
  const headers = opts.headers || {}; headers['Authorization'] = `Bearer ${getToken()}`; opts.headers = headers;
  const res = await fetch(url, opts);
  if(res.status===401){ clearToken(); location.reload(); }
  return res;
}

// Login
$('#loginBtn')?.addEventListener('click', async ()=>{
  const email = $('#email').value.trim(); const password = $('#password').value;
  const res = await fetch(API.login,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({email,password})});
  if(!res.ok){ toast('Invalid credentials'); return; }
  const data = await res.json(); setToken(data.token);
  $('#loginPanel').style.display='none';
  const panel = $('#adminPanel'); panel.style.display='block'; panel.classList.add('visible');
  initAdmin();
});
$('#logoutBtn')?.addEventListener('click', ()=>{ clearToken(); location.href='/admin.html'; });

// Initialize if token exists
if(getToken()){ $('#loginPanel').style.display='none'; const panel=$('#adminPanel'); panel.style.display='block'; panel.classList.add('visible'); }

// SignalR for realtime
let hubConnection = null;
async function initHub(){
  try{
    hubConnection = new signalR.HubConnectionBuilder().withUrl('/hubs/stats').withAutomaticReconnect().build();
    hubConnection.on('statsUpdated', applyStatsPayload);
    hubConnection.on('activity', a=>prependActivity(a));
    await hubConnection.start();
  }catch(e){ console.warn('Hub failed', e); }
}

function applyStatsPayload(p){
  if(!p) return; $('#kpiEvents').textContent = p.totalEvents; $('#kpiAttendees').textContent = p.totalAttendees; $('#kpiCheckIns').textContent = p.totalCheckIns;
  let top = '-'; if(p.eventsByCategory){ const entries = Object.entries(p.eventsByCategory); if(entries.length){ entries.sort((a,b)=>b[1]-a[1]); top = entries[0][0]; }}
  $('#kpiTopCat').textContent = top;
}

function prependActivity(a){
  const li = document.createElement('li');
  const t = (a.at || new Date().toISOString()).toString();
  li.innerHTML = `<span class="badge">${a.type||'Activity'}</span> ${a.message||''} <span class="muted" style="float:right">${new Date(t).toLocaleString()}</span>`;
  const ul = $('#activity'); ul.prepend(li); const max=50; while(ul.children.length>max) ul.removeChild(ul.lastChild);
  handleActivityRefreshBoard(a);
}

// Enhance SignalR activity handler to refresh board on check-in/checkout
async function handleActivityRefreshBoard(a){
  if(!a) return; const t = (a.type||'').toLowerCase();
  if(t === 'checkin' || t === 'checkout'){ await loadCheckedInBoard(); }
}

// Stats + Activity load
async function loadStats(){ const res = await afetch(API.stats); if(res.ok){ const data = await res.json(); applyStatsPayload({ totalEvents:data.totalEvents, totalAttendees:data.totalAttendees, totalCheckIns:data.totalCheckIns, eventsByCategory:data.eventsByCategory }); }}
async function loadActivity(){ const res = await afetch(API.activity); if(res.ok){ const items = await res.json(); $('#activity').innerHTML=''; items.forEach(a=>prependActivity(a)); }}

// Categories
async function loadCategoriesSelects(){
  const res = await afetch(API.categories); const data = res.ok? await res.json():[];
  const selects = ['#evCategory','#ciEvent'];
  selects.forEach(id=>{ const s=$(id); if(s){ s.innerHTML=''; data.forEach(c=>{}); }});
  // For categories select we need names for events; for ci event we load events separately.
  const evCat = $('#evCategory'); evCat.innerHTML=''; const cats = data; cats.forEach(c=>{ const opt=document.createElement('option'); opt.value=c.id; opt.textContent=c.name; evCat.appendChild(opt); });
  // Category list UI
  const list = $('#catList'); list.innerHTML=''; cats.forEach(c=>{ const li=document.createElement('li'); li.className='badge'; li.textContent=c.name; list.appendChild(li); });
}
$('#addCat')?.addEventListener('click', async ()=>{
  const name = $('#catName').value.trim(); if(!name) return toast('Enter a name');
  const res = await afetch(API.categories,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({name})});
  if(res.ok){ $('#catName').value=''; await loadCategoriesSelects(); toast('Category added'); } else { toast('Failed'); }
});

// Events
async function loadEventsAdmin(){
  const res = await afetch(API.events); const data = res.ok? await res.json():[];
  const wrap = $('#eventsAdminList'); wrap.innerHTML='';
  data.forEach(e=>{
    const card = document.createElement('div'); card.className='card';
    card.innerHTML = `<div class="title">${e.title}</div><div class="meta">${new Date(e.date).toLocaleString()} • ${e.categoryName}</div><div class="meta">${e.location}</div><div style="margin-top:8px;display:flex;gap:8px"><button data-id="${e.id}" class="del btn-outline">Delete</button></div>`;
    wrap.appendChild(card);
  });
  wrap.querySelectorAll('.del').forEach(btn=>btn.addEventListener('click', async ev=>{
    const id = ev.target.getAttribute('data-id'); if(!confirm('Delete event?')) return;
    const res2 = await afetch(`${API.events}/${id}`,{method:'DELETE'}); if(res2.ok){ toast('Deleted'); loadEventsAdmin(); } else toast('Failed');
  }));
  // Populate event selects for manual check-in only
  const s=$('#ciEvent'); if(s){ s.innerHTML=''; data.forEach(e=>{ const opt=document.createElement('option'); opt.value=e.id; opt.textContent=`${e.title} (${new Date(e.date).toLocaleDateString()})`; s.appendChild(opt); }); }
}

// Create Event handler
$('#createEvent')?.addEventListener('click', async ()=>{
  const title = $('#evTitle')?.value.trim();
  const dateVal = $('#evDate')?.value; // datetime-local value
  const location = $('#evLocation')?.value.trim();
  const categoryId = $('#evCategory')?.value;
  const description = $('#evDesc')?.value.trim();
  const isActive = !!$('#evActive')?.checked;

  if(!title){ return toast('Enter a title'); }
  if(!dateVal){ return toast('Pick a date/time'); }
  if(!location){ return toast('Enter a location'); }
  if(!categoryId){ return toast('Choose a category'); }

  // Send as received from input; backend expects ISO 8601 without timezone which .NET can parse
  const payload = { title, description: description || null, date: dateVal, location, categoryId: Number(categoryId), isActive };

  try{
    const res = await afetch(API.events, { method:'POST', headers:{ 'Content-Type':'application/json' }, body: JSON.stringify(payload) });
    if(res.ok){
      toast('Event created');
      // clear inputs
      $('#evTitle').value = '';
      $('#evDate').value = '';
      $('#evLocation').value = '';
      $('#evDesc').value = '';
      $('#evActive').checked = true;
      await loadEventsAdmin();
      await loadStats();
    } else {
      const txt = await res.text();
      toast(txt || 'Create failed');
    }
  } catch {
    toast('Network error');
  }
});

// Attendees
async function loadAttendees(q){
  const url = q? `${API.attendees}?q=${encodeURIComponent(q)}`: API.attendees;
  const res = await afetch(url); const data = res.ok? await res.json():[]; const tb = $('#attTable'); tb.innerHTML='';
  data.forEach(a=>{ const tr=document.createElement('tr'); tr.innerHTML=`<td>${a.name}</td><td>${a.email}</td><td><button class="btn-outline" data-id="${a.id}">Delete</button></td>`; tb.appendChild(tr); });
  tb.querySelectorAll('button').forEach(b=>b.addEventListener('click', async ev=>{ const id=ev.target.getAttribute('data-id'); if(!confirm('Delete attendee?')) return; const r=await afetch(`${API.attendees}/${id}`,{method:'DELETE'}); toast(r.ok?'Deleted':'Failed'); loadAttendees($('#atSearch').value.trim()); }));
  // Populate attendee selects
  const selIds=['#ciAttendee']; selIds.forEach(id=>{ const s=$(id); if(s){ s.innerHTML=''; data.forEach(a=>{ const opt=document.createElement('option'); opt.value=a.id; opt.textContent=`${a.name} (${a.email})`; s.appendChild(opt); }); }});
}
$('#createAttendee')?.addEventListener('click', async ()=>{
  const name=$('#atName').value.trim(); const email=$('#atEmail').value.trim(); const phone=$('#atPhone').value.trim(); const company=$('#atCompany').value.trim();
  if(!name||!email){ toast('Name and email required'); return; }
  const res = await afetch(API.attendees,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({name,email,phone,company})});
  toast(res.ok?'Added':'Failed'); if(res.ok){ $('#atName').value=$('#atEmail').value=$('#atPhone').value=$('#atCompany').value=''; loadAttendees(); }
});
$('#searchAttendees')?.addEventListener('click', ()=> loadAttendees($('#atSearch').value.trim()) );
$('#importCsv')?.addEventListener('click', async ()=>{
  const f=$('#csvFile').files[0]; if(!f){ toast('Select CSV'); return; }
  const fd=new FormData(); fd.append('file', f);
  const res = await afetch(`${API.attendees}/import`,{method:'POST',body:fd});
  if(res.ok){ const sum=await res.json(); toast(`Imported ${sum.inserted}, skipped ${sum.skipped}`); loadAttendees(); } else toast('Import failed');
});
$('#exportCsv')?.addEventListener('click', async (e)=>{
  e.preventDefault(); const res = await afetch(`${API.attendees}/export`); if(!res.ok){ toast('Export failed'); return; }
  const blob = await res.blob(); const url = URL.createObjectURL(blob); const a=document.createElement('a'); a.href=url; a.download='attendees.csv'; a.click(); URL.revokeObjectURL(url);
});

// Manual Check-In
$('#doCheckIn')?.addEventListener('click', async ()=>{
  const EventId=+$('#ciEvent').value; const AttendeeId=+$('#ciAttendee').value; if(!EventId||!AttendeeId){ toast('Select both'); return; }
  const res = await afetch(API.manualCheckIn,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({eventId:EventId,attendeeId:AttendeeId})});
  if(res.ok){ toast('Checked in'); } else { const txt=await res.text(); toast(txt||'Failed'); }
});

// Navigation quick actions
$('#goEvents')?.addEventListener('click', ()=>document.getElementById('eventsSec').scrollIntoView({behavior:'smooth'}));
$('#goAttendees')?.addEventListener('click', ()=>document.getElementById('attendeesSec').scrollIntoView({behavior:'smooth'}));
$('#goCheckIns')?.addEventListener('click', ()=>document.getElementById('checkinsSec').scrollIntoView({behavior:'smooth'}));
$('#goCategories')?.addEventListener('click', ()=>document.getElementById('categoriesSec').scrollIntoView({behavior:'smooth'}));
document.getElementById('goCheckedIn')?.addEventListener('click', async ()=>{ document.getElementById('checkinsByEventSec').scrollIntoView({behavior:'smooth'}); await loadCheckedInBoard(); });

// QR Scanner (Admin)
let adminStream = null; let adminRaf = null;
const adminVideo = document.getElementById('adminVideo');
const adminCanvas = document.getElementById('adminCanvas');
const adminCtx = adminCanvas ? adminCanvas.getContext('2d') : null;

async function startAdminCamera(){
  try{
    adminStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
    adminVideo.srcObject = adminStream; await adminVideo.play();
    adminCanvas.width = adminVideo.videoWidth || 640;
    adminCanvas.height = adminVideo.videoHeight || 480;
    // Keep canvas hidden; use it offscreen for decoding
    scanAdminLoop();
  }catch(err){ toast('Camera access denied'); }
}

function stopAdminCamera(){
  if(adminRaf) cancelAnimationFrame(adminRaf);
  if(adminStream){ adminStream.getTracks().forEach(t=>t.stop()); adminStream=null; }
  // Ensure canvas stays hidden
  adminCanvas?.classList.add('hidden');
}

async function handleScanPayload(data){
  try{
    const res = await afetch('/api/checkins/scan', { method:'POST', headers:{ 'Content-Type':'application/json' }, body: JSON.stringify({ payload: data }) });
    if(res.ok){
      const info = await res.json();
      document.getElementById('adminScanResult').textContent = `OK: ${info.attendee?.Name || info.attendee?.name || ''} • ${info.attendee?.Email || info.attendee?.email || ''} • ${info.ev?.title || info.ev?.Title || ''}`;
      toast('Checked in');
      // Stats will update via SignalR if connected
    } else if(res.status === 409){
      const info = await res.json().catch(()=>({}));
      document.getElementById('adminScanResult').textContent = `Already checked in: ${info.attendee?.Name || info.attendee?.name || ''} • ${info.attendee?.Email || info.attendee?.email || ''}`;
      toast('Already checked in');
    } else {
      const txt = await res.text(); toast(txt || 'Scan failed');
    }
  }catch{ toast('Network error'); }
}

function scanAdminLoop(){
  if(!adminCtx) return;
  adminCtx.drawImage(adminVideo, 0, 0, adminCanvas.width, adminCanvas.height);
  const img = adminCtx.getImageData(0, 0, adminCanvas.width, adminCanvas.height);
  const code = window.jsQR ? jsQR(img.data, img.width, img.height) : null;
  if(code && code.data){
    stopAdminCamera();
    handleScanPayload(code.data);
    return;
  }
  adminRaf = requestAnimationFrame(scanAdminLoop);
}

document.getElementById('startAdminScan')?.addEventListener('click', startAdminCamera);

document.getElementById('stopAdminScan')?.addEventListener('click', stopAdminCamera);

document.getElementById('scanImageBtn')?.addEventListener('click', async ()=>{
  const file = document.getElementById('qrImage')?.files?.[0];
  if(!file){ toast('Choose an image'); return; }
  const img = new Image();
  img.onload = ()=>{
    adminCanvas.width = img.width; adminCanvas.height = img.height; // keep hidden
    adminCtx.drawImage(img, 0, 0);
    const data = adminCtx.getImageData(0, 0, adminCanvas.width, adminCanvas.height);
    const code = window.jsQR ? jsQR(data.data, data.width, data.height) : null;
    if(code && code.data){ handleScanPayload(code.data); } else { toast('No QR found'); }
  };
  img.onerror = ()=> toast('Invalid image');
  img.src = URL.createObjectURL(file);
});

// Quick action scroll
document.getElementById('goScanner')?.addEventListener('click', ()=>document.getElementById('scannerSec').scrollIntoView({behavior:'smooth'}));

// Checked-in Board
function renderCheckedInBoard(items){
  const wrap = document.getElementById('checkedInList'); if(!wrap) return; wrap.innerHTML = '';
  if(!items || !items.length){ wrap.innerHTML = '<p class="muted">No check-ins yet</p>'; return; }
  items.forEach(ev => {
    const card = document.createElement('div'); card.className='card';
    const list = (ev.attendees||[]).map(a=>`<li data-attendee-id="${a.id}" data-id="${a.id}" data-event-id="${ev.eventId}">${a.name} <span class="muted">(${a.email})</span> <button class="btn-outline btn-sm checkout-btn checkout" aria-label="Checkout ${a.name}">Checkout</button></li>`).join('');
    card.innerHTML = `<div class="title">${ev.eventTitle}</div>
      <div class="meta">${new Date(ev.eventDate).toLocaleString()}</div>
      <ul class="checkedin-list" style="margin:10px 0 0 16px; padding:0; list-style:disc">${list}</ul>`;
    wrap.appendChild(card);
  });
}

// Delegate click for checkout buttons
const checkedInContainer = document.getElementById('checkedInList');
checkedInContainer?.addEventListener('click', async (e)=>{
  const btn = e.target.closest('button.checkout-btn, button.checkout');
  if(!btn) return;
  const li = btn.closest('li'); if(!li){ console.error('Checkout: missing <li> context'); return; }
  const attendeeId = li.getAttribute('data-attendee-id') || li.getAttribute('data-id');
  const eventId = li.getAttribute('data-event-id');
  if(!attendeeId){ console.error('Checkout: missing attendeeId on row', li); toast('Internal error: no attendee id'); return; }
  if(!eventId){ console.error('Checkout: missing eventId on row', li); toast('Internal error: no event id'); return; }
  if(!confirm('Mark this attendee as checked out?')) return;
  btn.disabled = true;
  try{
    const url = `/api/attendees/${encodeURIComponent(attendeeId)}/checkout?eventId=${encodeURIComponent(eventId)}`;
    const res = await afetch(url, { method:'POST', headers:{ 'Content-Type':'application/json' }, credentials:'include' });
    const ct = res.headers?.get?.('content-type') || '';
    if(res.ok){
      toast('Checked out');
      li.remove();
    } else {
      const body = await res.json().catch(()=>({}));
      const msg = (body && (body.error || body.message)) ? (body.error || body.message) : JSON.stringify(body);
      toast(`Checkout failed (status ${res.status})${msg?': '+msg:''}`);
      btn.disabled = false;
    }
  }catch(err){
    console.error('Checkout network error', err);
    toast('Network error');
    btn.disabled = false;
  }
});

async function loadCheckedInBoard(){
  try{
    const res = await afetch('/api/dashboard/checkins/by-event');
    if(!res.ok){ console.debug('loadCheckedInBoard non-200', res.status); return; }
    const data = await res.json();
    renderCheckedInBoard(data);
  }catch{ /* ignore */ }
}

async function initAdmin(){ await initHub(); await loadStats(); await loadActivity(); await loadCategoriesSelects(); await loadEventsAdmin(); await loadAttendees(); await loadCheckedInBoard(); }

if(getToken()){ initAdmin(); }
