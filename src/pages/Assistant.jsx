import {useState} from 'react';
import {Link} from 'react-router-dom';
import {Bot, Search, Send, Sparkles, BookOpen, MessageCircle, ArrowLeft} from 'lucide-react';
import SEO from '../components/SEO';
import {assistantApi} from '../services/api';

export default function AssistantPage(){
  const [mode,setMode]=useState('chat');
  const [query,setQuery]=useState('');
  const [busy,setBusy]=useState(false);
  const [error,setError]=useState('');
  const [answer,setAnswer]=useState(null);
  const [results,setResults]=useState([]);
  const submit=async e=>{
    e.preventDefault(); if(!query.trim()||busy)return;
    setBusy(true);setError('');setAnswer(null);setResults([]);
    try{if(mode==='search'){const data=await assistantApi.semanticSearch(query.trim());setResults(data.items||[])}else{setAnswer(await assistantApi.ask(query.trim()))}}
    catch(err){setError(err.message||'ارتباط با دستیار برقرار نشد.')}finally{setBusy(false)}
  };
  return <><SEO title="دستیار هوشمند Ashkan Nabz" description="جست‌وجوی معنایی و پرسش‌وپاسخ مستند بر اساس مقالات منتشرشده نبض." path="/assistant"/><section className="container assistant-page">
    <div className="breadcrumbs"><Link to="/">خانه</Link><span>←</span><span>دستیار هوشمند</span></div>
    <div className="assistant-hero"><span className="assistant-icon"><Bot size={28}/></span><span className="eyebrow"><i/> دستیار مطالعه نبض</span><h1>پرسش کن، <em>کشف کن.</em></h1><p>در مقاله‌های منتشرشده اشکان نبض جست‌وجو کن یا درباره محتوای آن‌ها سؤال بپرس. پاسخ‌ها بر پایه منابع قابل‌دسترسی مجله ارائه می‌شوند.</p></div>
    <div className="assistant-panel">
      <div className="assistant-modes"><button type="button" className={mode==='chat'?'active':''} onClick={()=>{setMode('chat');setAnswer(null);setResults([])}}><MessageCircle size={16}/> پرسش از مقالات</button><button type="button" className={mode==='search'?'active':''} onClick={()=>{setMode('search');setAnswer(null);setResults([])}}><Search size={16}/> جست‌وجوی معنایی</button></div>
      <form className="assistant-form" onSubmit={submit}><label className="sr-only" htmlFor="assistant-query">پرسش یا عبارت جست‌وجو</label><textarea id="assistant-query" rows="3" maxLength={mode==='chat'?1200:240} value={query} onChange={e=>setQuery(e.target.value)} placeholder={mode==='chat'?'مثلاً مقاله‌های نبض درباره آینده شهرها چه دیدگاه‌هایی مطرح کرده‌اند؟':'موضوع موردنظرت را با زبان طبیعی بنویس…'}/><div><small>{mode==='chat'?'پاسخ فقط بر اساس منابع بازیابی‌شده از نبض تولید می‌شود.':'نتایج بر اساس شباهت معنایی مرتب می‌شوند.'}</small><button className="member-primary" disabled={busy||!query.trim()}>{busy?'در حال بررسی…':mode==='chat'?'ارسال پرسش':'جست‌وجو'} {mode==='chat'?<Send size={16}/>:<Search size={16}/>}</button></div></form>
      {error&&<p className="assistant-error" role="alert">{error}</p>}
      {answer&&<section className="assistant-answer" aria-live="polite"><h2><Sparkles size={18}/> پاسخ دستیار</h2><p>{answer.answer}</p>{answer.sources?.length>0&&<div className="assistant-sources"><h3><BookOpen size={16}/> منابع استفاده‌شده</h3>{answer.sources.map(source=><Link key={source.slug} to={`/article/${source.slug}`} className="assistant-source"><span><b>{source.title}</b><small>{source.category} · شباهت {Math.round(source.similarity*100)}٪</small></span><ArrowLeft size={16}/></Link>)}</div>}<small className="assistant-disclaimer">این پاسخ تولیدشده با هوش مصنوعی است؛ برای برداشت دقیق، متن منابع را مطالعه کنید.</small></section>}
      {results.length>0&&<section className="assistant-results"><h2>{results.length} نتیجه مرتبط</h2>{results.map(item=><Link key={item.id} to={`/article/${item.slug}`} className="assistant-result"><span><small>{item.category} · {item.authorName}</small><b>{item.title}</b><p>{item.excerpt}</p></span><span className="assistant-score">{Math.round(item.similarity*100)}٪</span></Link>)}</section>}
      {mode==='search'&&results.length===0&&!busy&&!error&&answer===null&&<div className="assistant-empty">برای شروع، موضوع یا پرسش خود را بنویسید.</div>}
    </div>
  </section></>;
}
