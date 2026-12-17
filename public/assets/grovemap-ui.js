(() => {
 const drawer=document.querySelector('.sidebar'), toggle=document.querySelector('.drawer-toggle'), backdrop=document.querySelector('.drawer-backdrop'), mobile=matchMedia('(max-width: 768px)');
 function setDrawer(open,restore=true){if(!drawer)return;open=open&&mobile.matches;drawer.classList.toggle('open',open);toggle.setAttribute('aria-expanded',String(open));backdrop.hidden=!open;drawer.inert=mobile.matches&&!open;document.querySelector('.main-area').inert=open; if(open)drawer.querySelector('a')?.focus();else if(restore&&mobile.matches)toggle.focus();}
 if(toggle){toggle.addEventListener('click',()=>setDrawer(true));backdrop.addEventListener('click',()=>setDrawer(false));drawer.addEventListener('click',e=>{if(e.target.closest('a'))setDrawer(false,false)});mobile.addEventListener('change',()=>setDrawer(false,false));document.addEventListener('keydown',e=>{if(e.key==='Escape'&&drawer.classList.contains('open'))setDrawer(false)});setDrawer(false,false);}
 document.querySelectorAll('.toast').forEach(t=>{let timer;const stop=()=>clearTimeout(timer),start=()=>{stop();timer=setTimeout(()=>t.remove(),t.classList.contains('error')?7000:5000)};t.querySelector('button').addEventListener('click',()=>{stop();t.remove()});t.addEventListener('pointerenter',stop);t.addEventListener('pointerleave',start);t.addEventListener('focusin',stop);t.addEventListener('focusout',start);start()});
 document.querySelectorAll('[data-balance-cents]').forEach(field=>{const form=field.form,limit=BigInt(field.dataset.balanceCents),error=document.createElement('span');error.className='field-error live-balance-error';error.setAttribute('aria-live','polite');field.parentElement.append(error);const check=()=>{const raw=field.value.replace(/,/g,'');if(!/^\d+(?:\.\d{0,2})?$/.test(raw)){error.textContent='';return true;}const [whole,fraction='']=raw.split('.'),cents=BigInt(whole)*100n+BigInt(fraction.padEnd(2,'0'));const invalid=cents>limit;error.textContent=invalid?'The payment amount cannot exceed the outstanding balance.':'';if(invalid)field.setAttribute('aria-invalid','true');else field.removeAttribute('aria-invalid');return !invalid;};field.addEventListener('input',check);form.addEventListener('submit',e=>{if(!check()){e.preventDefault();e.stopImmediatePropagation();field.focus();}},true);check();});
 const dialog=document.querySelector('#confirm-dialog');let pending,submitter,approved=false;
 if(dialog){document.addEventListener('submit',e=>{const f=e.target;if(!f.matches('form[data-confirm]')||approved)return;e.preventDefault();pending=f;submitter=e.submitter;dialog.querySelector('#confirm-description').textContent=f.dataset.confirm;const summary=dialog.querySelector('#confirm-summary');summary.replaceChildren();for(const [label,value] of [['Buyer',f.dataset.buyer],['Account',f.dataset.account]]){if(value){const dt=document.createElement('dt'),dd=document.createElement('dd');dt.textContent=label;dd.textContent=value;summary.append(dt,dd)}}for(const [name,label] of Object.entries({amount:'Amount (PHP)',method:'Method',reference_number:'Receipt / reference',paid_at:'Receipt date',review_notes:'Review notes',reason_category:'Reason category',reason:'Reason'})){const field=f.elements.namedItem(name);if(field?.value){const dt=document.createElement('dt'),dd=document.createElement('dd');dt.textContent=label;dd.textContent=field.value;summary.append(dt,dd)}}dialog.showModal()});dialog.querySelector('[data-cancel]').onclick=()=>dialog.close();dialog.querySelector('[data-accept]').onclick=()=>{const f=pending,b=submitter;dialog.close();approved=true;try{f.requestSubmit(b||undefined)}finally{approved=false}};}
 const errorData=document.querySelector('#gm-validation-errors');if(errorData){try{const errors=JSON.parse(errorData.textContent);for(const [name,messages] of Object.entries(errors)){for(const field of document.querySelectorAll('input[name],select[name],textarea[name]')){if(field.name!==name||field.type==='hidden')continue;const parent=field.closest('.field-label,.password-group')||field.parentElement;field.setAttribute('aria-invalid','true');if(parent.querySelector('.field-error:not(.live-balance-error)'))continue;const error=document.createElement('span');error.className='field-error';error.textContent=messages.join(' ');error.id='gm-error-'+name.replace(/[^a-z0-9_-]/gi,'-')+'-'+Math.random().toString(36).slice(2);field.setAttribute('aria-describedby',error.id);parent.append(error);}}}catch(e){console.warn('Unable to display field errors');}}
 document.querySelectorAll('input[name="phone"],input[name="zip_code"]').forEach(field=>field.addEventListener('input',()=>{field.value=field.value.replace(/[^0-9]/g,'');}));
 document.querySelectorAll('[data-row-link]').forEach(row=>row.addEventListener('click',e=>{if(!e.target.closest('a,button,input,select,textarea'))location.assign(row.dataset.rowLink)}));

 const auditDialog=document.querySelector('#audit-dialog');
 if(auditDialog){
  const content=auditDialog.querySelector('#audit-dialog-content');let activeRequest,returnFocus;
  async function openAudit(url,trigger){
   activeRequest?.abort();const controller=new AbortController();activeRequest=controller;returnFocus=trigger;
   content.textContent='Loading audit details…';content.setAttribute('aria-busy','true');
   if(!auditDialog.open)auditDialog.showModal();
   try{const endpoint=new URL(url,location.href);endpoint.searchParams.set('dialog','1');
    const response=await fetch(endpoint,{signal:controller.signal,headers:{'Accept':'text/html'}});
    if(!response.ok||response.redirected)throw new Error('Unable to load');
    const html=await response.text();if(activeRequest!==controller||!auditDialog.open)return;
    content.innerHTML=html;
   }catch(error){if(error.name!=='AbortError'&&activeRequest===controller){content.textContent='Unable to load audit details. Close this window and try again.';}}
   finally{if(activeRequest===controller)content.removeAttribute('aria-busy');}
  }
  document.querySelectorAll('[data-audit-link]').forEach(row=>{const link=row.querySelector('[data-audit-open]');
   link.addEventListener('click',e=>{if(e.ctrlKey||e.metaKey||e.shiftKey||e.altKey)return;e.preventDefault();openAudit(link.href,link);});
   row.addEventListener('click',e=>{if(!e.target.closest('a,button,input,select,textarea'))openAudit(row.dataset.auditLink,link);});
  });
  auditDialog.querySelector('[data-audit-close]').addEventListener('click',()=>auditDialog.close());
  auditDialog.addEventListener('click',e=>{if(e.target===auditDialog){const r=auditDialog.getBoundingClientRect();if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)auditDialog.close();}});
  auditDialog.addEventListener('close',()=>{activeRequest?.abort();activeRequest=null;content.replaceChildren();content.removeAttribute('aria-busy');returnFocus?.focus();});
 }
 document.querySelectorAll('table').forEach(table=>{const labels=[...table.querySelectorAll('thead tr:first-child th')].map(th=>th.textContent.trim());table.querySelectorAll('tbody tr').forEach(row=>[...row.cells].forEach((cell,i)=>{if(cell.colSpan===1&&labels[i])cell.dataset.label=labels[i]}))});
 function format(input){const old=input.value,pos=input.selectionStart??old.length;const count=old.slice(0,pos).replace(/,/g,'').length;if(!/^[-+]?\d[\d,]*(?:\.\d*)?$|^$|^[-+]$|^\.\d*$/.test(old))return;let clean=old.replace(/,/g,'');if(clean.startsWith('-')||clean.startsWith('+')||(clean.split('.')[1]||'').length>2)return;let [whole,...rest]=clean.split('.');let value=whole.replace(/\B(?=(\d{3})+(?!\d))/g,',')+(rest.length?'.'+rest.join('').slice(0,2):'');input.value=value;let n=0,i=0;while(i<value.length&&n<count){if(value[i]!==',')n++;i++}input.setSelectionRange(i,i)}
 document.querySelectorAll('[data-money]').forEach(input=>{input.addEventListener('input',()=>format(input));format(input)});
})();

document.addEventListener('click',e=>{const f=e.target;if(f.matches('input[type=date]')&&!f.disabled&&!f.readOnly){try{f.showPicker?.()}catch{}}});
