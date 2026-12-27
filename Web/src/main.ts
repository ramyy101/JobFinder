import {Component,inject,ChangeDetectorRef} from '@angular/core';
import {bootstrapApplication} from '@angular/platform-browser';
import {HttpClient,provideHttpClient} from '@angular/common/http';
import {firstValueFrom} from 'rxjs';
interface Job {
 id:number;title:string;description:string;company:string;location:string;mode:string;level:string;employment:string;salary:string;skills:string;requirements:string;
}
interface Application {id:number;jobId:number;title:string;email:string;note:string;portfolio:string;status:string}
@Component({selector:'jobs-root',standalone:true,templateUrl:'./jobs.html',styleUrl:'./jobs.css'})
class Jobs {
 keys=["title","company","location","mode","employment","level","salary","skills"] as const;count(s:string){return this.applications.filter(a=>a.status===s).length}
 http=inject(HttpClient);view=inject(ChangeDetectorRef);
 jobs:Job[]=[];applications:Application[]=[];selected?:Job;
 role='User';token='';email='';status='';panel='';page='Find jobs';busy=false;loading=true;
 query='';location='';mode='';level='';draft?:Job;
 get employer(){return this.role!=='User'}
 get nav(){return this.employer?['My jobs','Applicants']:['Find jobs','Saved','Applications']}
 get filtered(){return this.jobs.filter(j=> (this.page!=='Saved'||this.saved.includes(j.id))&&
 [j.title,j.skills,j.company,j.description].join(' ').toLowerCase().includes(this.query.toLowerCase().trim())&&
 (!this.mode||this.mode===j.mode)&&(!this.level||this.level===j.level)&&(!this.location||this.location===j.location))}
 options(k:'mode'|'level'|'location'){return [...new Set(this.jobs.map(j=>j[k]).filter(Boolean))]}
 get saved():number[]{try{return JSON.parse(localStorage.getItem('savedJobs')||'[]')}catch{return []}}
 save(id:number){localStorage.setItem('savedJobs',JSON.stringify(this.saved.includes(id)?this.saved.filter(x=>x!==id):[...this.saved,id]));this.choose()}
 choose(){if(!this.filtered.some(j=>j.id===this.selected?.id))this.selected=this.filtered[0]}
 reset(){this.query=this.location=this.mode=this.level='';this.choose()}
 go(p:string){this.status='';this.page=p;this.reset();if(p==='Applications'&&!this.token)this.panel='Sign in'}
 applied(id:number){return this.applications.find(a=>a.jobId===id)}
 label(id:number){return this.jobs.find(j=>j.id===id)?.company||'Employer'}
 initials(s:string){return (s||'J').split(' ').map(x=>x[0]).join('').toUpperCase().slice(0,2)}
 constructor(){this.refresh()}
 async call(method:string,path:string,body?:unknown){
  return await firstValueFrom(this.http.request<any>(method,'/api/'+path,{body,headers:this.token?{Authorization:'Bearer '+this.token}:{}}))
 }
 fail(e:any){this.status=typeof e.error==='string'?e.error:e.status===401?'Please sign in with valid credentials.':'Could not complete the request. Try again.'}
 async refresh(){
  try{
   this.jobs=await this.call('GET',this.employer?'owned':'jobs');
   if(this.token)this.applications=await this.call('GET',this.employer?'applicants':'mine');
   this.selected=this.jobs.find(j=>j.id===this.selected?.id);this.choose()
  }catch(e){this.fail(e)}finally{this.loading=false;this.view.markForCheck()}
 }
 async send(method:string,path:string,body:any){
  if(this.busy)return;
  this.busy=true;this.status='';
  try{
   await this.call(method,path,body);
   this.panel='';
   if(path.endsWith('/apply'))this.go('Applications');
   if(path==='jobs')this.reset();
   await this.refresh()
  }catch(e){this.fail(e)}finally{this.busy=false;this.view.markForCheck()}
 }
 async submit(form:HTMLFormElement){
  const data=Object.fromEntries(new FormData(form).entries());
  if(this.panel==='Apply')return this.send('POST','jobs/'+this.selected!.id+'/apply',data);
  if(this.panel==='Publish job')return this.send(this.draft?'PUT':'POST',this.draft?'jobs/'+this.draft.id:'jobs',data);
  this.busy=true;this.status='';
  try{
   if(this.panel==='Register')await this.call('POST','register',data);
   const u=await this.call('POST','login',data);
   this.token=u.token;this.role=u.role;this.email=String(data['email']);this.panel='';
   this.go(this.employer?'My jobs':this.page);await this.refresh()
  }catch(e){this.fail(e)}finally{this.busy=false;this.view.markForCheck()}
 }
 open(p:string,j?:Job){this.panel=p;this.status='';this.draft=j}
 logout(){window.location.reload()}
}
bootstrapApplication(Jobs,{providers:[provideHttpClient()]});
