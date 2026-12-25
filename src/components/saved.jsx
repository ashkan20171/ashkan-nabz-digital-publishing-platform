import {createContext,useContext,useEffect,useState} from 'react';
const SavedContext=createContext(null);
export function SavedProvider({children}){const [ids,setIds]=useState(()=>{try{return JSON.parse(localStorage.getItem('nabz-saved')||'[]')}catch{return []}});useEffect(()=>localStorage.setItem('nabz-saved',JSON.stringify(ids)),[ids]);const toggle=id=>setIds(prev=>prev.includes(id)?prev.filter(x=>x!==id):[...prev,id]);return <SavedContext.Provider value={{ids,has:id=>ids.includes(id),toggle}}>{children}</SavedContext.Provider>}
export function useSaved(){const value=useContext(SavedContext);if(!value)throw new Error('useSaved must be used inside SavedProvider');return value}
