import {useEffect,useState} from 'react';
import {Link} from 'react-router-dom';
import {apiRequest} from '../services/api';

export default function PollsPage(){
 const [poll,setPoll]=useState(null),[choice,setChoice]=useState(''),[error,setError]=useState(''),[busy,setBusy]=useState(false);
 const load=()=>apiRequest('/polls').then(x=>{setPoll(x);setChoice(x?.myVote?String(x.myVote):'')}).catch(e=>setError(e.message));
 useEffect(()=>{load()},[]);
 const vote=async e=>{e.preventDefault();if(!choice)return;setBusy(true);setError('');try{const result=await apiRequest(`/polls/${poll.id}/vote`,{method:'POST',body:JSON.stringify({optionId:Number(choice)})});setPoll(result)}catch(e){setError(e.message);load()}finally{setBusy(false)}};
 return <main className="container archive-page" dir="rtl"><span className="eyebrow">صدای مخاطبان</span><h1>نظرسنجی <em>نبض</em></h1>{error&&<p role="alert" className="poll-error">{error}</p>}{!poll?<section className="poll-card"><h2>در حال حاضر نظرسنجی فعالی وجود ندارد.</h2><p>برای خواندن تازه‌ترین مطالب به صفحه اصلی سر بزنید.</p><Link className="text-link" to="/">بازگشت به خانه</Link></section>:<section className="poll-card"><h2>{poll.question}</h2><p className="poll-meta">{poll.totalVotes} رأی ثبت شده</p><form onSubmit={vote}>{poll.options.map(o=><label className={`poll-option ${poll.myVote?'voted':''}`} key={o.id}><input type="radio" name="poll" value={o.id} checked={choice===String(o.id)} onChange={e=>setChoice(e.target.value)} disabled={!!poll.myVote}/><span>{o.text}</span>{poll.myVote&&<b>{poll.totalVotes?Math.round(o.votes*100/poll.totalVotes):0}% · {o.votes} رأی</b>}</label>)}{!poll.myVote&&<button className="admin-primary" disabled={!choice||busy}>{busy?'در حال ثبت…':'ثبت رأی'}</button>}</form>{poll.myVote&&<p className="poll-success">رأی شما ثبت شده است. از مشارکت شما سپاسگزاریم.</p>}</section>}</main>
}
