import {BrowserRouter,Routes,Route,useLocation,Navigate} from 'react-router-dom';
import {useEffect} from 'react';
import {HelmetProvider} from 'react-helmet-async';
import {Shell} from './components/Layout';
import {SavedProvider} from './components/saved';
import {Home,Article,Category,SearchPage,SavedPage,Authors,About,Legal,PublicContentPage,AuthorProfile} from './pages/Pages';
import {AdminLogin,AdminDashboard,AdminStories,AdminCategories,AdminComments,AdminNewsletter,AdminUsers,AdminEditorial,AdminSitePages,AdminNavigation,AdminAds,AdminContributors,AdminMedia,AdminProfile,AdminPolls,AdminCoupons,AdminCampaigns,AdminFinance,AdminOperations} from './pages/Admin';
import {authApi} from './services/api';
import PollsPage from './pages/Polls';
import {MemberAccess,MemberAccount} from './pages/Account';
import AssistantPage from './pages/Assistant';
import OrganizationPage from './pages/Organization';
import SupportPage from './pages/Support';
import AdminSupport from './pages/AdminSupport';
function ScrollToTop(){const {pathname}=useLocation();useEffect(()=>{window.scrollTo({top:0,behavior:'instant'});},[pathname]);return null;}
function NotFound(){return <section className="container archive-page"><span className="eyebrow">۴۰۴</span><h1>این صفحه <em>پیدا نشد.</em></h1><a className="text-link" href="/">بازگشت به خانه</a></section>}
function RequireAdmin({children}){return authApi.hasToken()?children:<Navigate to="/admin/login" replace/>;}
function Public({children}){return <Shell>{children}</Shell>}
function Protected({children}){return <RequireAdmin>{children}</RequireAdmin>}
export default function App(){return <HelmetProvider><BrowserRouter><SavedProvider><ScrollToTop/><Routes>
<Route path="/admin/login" element={<AdminLogin/>}/>
<Route path="/account/login" element={<Public><MemberAccess/></Public>}/>
<Route path="/account/register" element={<Public><MemberAccess/></Public>}/>
<Route path="/account" element={<Public><MemberAccount/></Public>}/>
<Route path="/organization" element={<Public><OrganizationPage/></Public>}/>
<Route path="/support" element={<Public><SupportPage/></Public>}/>
<Route path="/admin" element={<Protected><AdminDashboard/></Protected>}/>
<Route path="/admin/stories" element={<Protected><AdminStories/></Protected>}/>
<Route path="/admin/categories" element={<Protected><AdminCategories/></Protected>}/>
<Route path="/admin/comments" element={<Protected><AdminComments/></Protected>}/>
<Route path="/admin/newsletter" element={<Protected><AdminNewsletter/></Protected>}/>
<Route path="/admin/campaigns" element={<Protected><AdminCampaigns/></Protected>}/>
<Route path="/admin/finance" element={<Protected><AdminFinance/></Protected>}/>
<Route path="/admin/operations" element={<Protected><AdminOperations/></Protected>}/>
<Route path="/admin/support" element={<Protected><AdminSupport/></Protected>}/>
<Route path="/admin/users" element={<Protected><AdminUsers/></Protected>}/>
<Route path="/admin/editorial" element={<Protected><AdminEditorial/></Protected>}/>
<Route path="/admin/site-pages" element={<Protected><AdminSitePages/></Protected>}/>
<Route path="/admin/navigation" element={<Protected><AdminNavigation/></Protected>}/>
<Route path="/admin/ads" element={<Protected><AdminAds/></Protected>}/>
<Route path="/admin/contributors" element={<Protected><AdminContributors/></Protected>}/>
<Route path="/admin/media" element={<Protected><AdminMedia/></Protected>}/>
<Route path="/admin/profile" element={<Protected><AdminProfile/></Protected>}/>
<Route path="/admin/polls" element={<Protected><AdminPolls/></Protected>}/>
<Route path="/admin/coupons" element={<Protected><AdminCoupons/></Protected>}/>
<Route path="/" element={<Public><Home/></Public>}/>
<Route path="/article/:slug" element={<Public><Article/></Public>}/>
<Route path="/category/:name" element={<Public><Category/></Public>}/>
<Route path="/search" element={<Public><SearchPage/></Public>}/>
<Route path="/assistant" element={<Public><AssistantPage/></Public>}/>
<Route path="/saved" element={<Public><SavedPage/></Public>}/>
<Route path="/polls" element={<Public><PollsPage/></Public>}/>
<Route path="/authors" element={<Public><Authors/></Public>}/>
<Route path="/authors/:id" element={<Public><AuthorProfile/></Public>}/>
<Route path="/about" element={<Public><About/></Public>}/>
<Route path="/page/:slug" element={<Public><PublicContentPage/></Public>}/>
<Route path="/privacy" element={<Public><Legal type="privacy"/></Public>}/>
<Route path="/terms" element={<Public><Legal type="terms"/></Public>}/>
<Route path="*" element={<Public><NotFound/></Public>}/>
</Routes></SavedProvider></BrowserRouter></HelmetProvider>}
