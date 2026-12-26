import {Component,inject,ChangeDetectorRef} from '@angular/core';
import {bootstrapApplication} from '@angular/platform-browser';
import {HttpClient,provideHttpClient} from '@angular/common/http';
import {firstValueFrom} from 'rxjs';

@Component({selector:'jobs-root',standalone:true,template:`
<h1>Job Finder</h1>
@if (!token) {
<section><input #email type="email" placeholder="Email"><input #pw type="password" placeholder="Password">
@if(register){<input type="password" placeholder="Confirm password" (input)="confirm=$any($event.target).value">
<select (change)="role=$any($event.target).value"><option>User</option><option>Company</option></select>}
<button (click)="auth(email.value,pw.value)">{{register?'Create account':'Sign in'}}</button>
<button (click)="register=!register; role='User'">{{register?'Back':'Register'}}</button></section>
} @else {
<button (click)="logout()">Sign out</button>
@if(role!=='User'){
<section><input #title placeholder="Job title"><input #desc placeholder="Description">
<button (click)="change('POST','jobs',{title:title.value,description:desc.value})">Post job</button></section>}
<h2>Applications</h2>
@for(a of applications;track a.id){<article>{{a.title}} · {{a.email}} {{a.status}}
@if(role!=='User'){@for(status of ['Accepted','Rejected','Pending'];track status){
<button (click)="change('PUT','applications/'+a.id,{status})">{{status}}</button>}}</article>}
}
<p role="status">{{message}}</p><h2>Open jobs</h2>
@for(j of jobs;track j.id){<article><b>{{j.title}}</b><p>{{j.description}}</p>
@if(token && role==='User'){<button (click)="change('POST','jobs/'+j.id+'/apply')">Apply</button>}
</article>}`})
class Jobs {
 private readonly view=inject(ChangeDetectorRef);
 http=inject(HttpClient);
 jobs:any[]=[]; applications:any[]=[]; role='User'; token=''; message=''; register=false; confirm='';
 constructor(){this.refresh()}
 async request(method:string,path:string,body?:unknown){
   try{return await firstValueFrom(this.http.request<any>(method,'/api/'+path,{body,headers:{Authorization:'Bearer '+this.token}}))}
   catch(e:any){this.message=typeof e.error==='string'?e.error:'Request failed ('+e.status+'). Check your details or sign in again.';this.view.markForCheck();return undefined}
 }
 async auth(email:string,password:string){
   const data={email,password,confirmPassword:this.confirm,role:this.role};
   if(this.register && await this.request('POST','register',data)===undefined)return;
   const user=await this.request('POST','login',data);
   if(user){this.token=user.token;this.role=user.role;this.message='';this.view.markForCheck();await this.refresh()}
 }
 logout(){location.reload()}
 async change(method:string,path:string,body?:unknown){
   if(await this.request(method,path,body)!==undefined){this.message='Saved';this.view.markForCheck();await this.refresh()}
 }
 async refresh(){
   this.jobs=await this.request('GET','jobs')??[];
   this.view.markForCheck();
   if(this.token)this.applications=await this.request('GET',this.role==='User'?'mine':'applicants')??[];
   this.view.markForCheck();
 }
}
bootstrapApplication(Jobs,{providers:[provideHttpClient()]});
