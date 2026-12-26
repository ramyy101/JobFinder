<%@ WebService Language="C#" Class="JobService" %>
using System;
using System.Net;
using System.IO;
using System.Web.Services;
using System.Web.Script.Serialization;

[WebService(Namespace="urn:jobfinder")]
public class JobService:WebService {
    private string Send(string method,string path,string token,object data){
        using(var client=new WebClient()){
            client.Headers["Authorization"]="Bearer "+token;
            client.Headers["Content-Type"]="application/json";
            client.Encoding=System.Text.Encoding.UTF8;
            var url=System.Configuration.ConfigurationManager.AppSettings["JobsUrl"]+path;
            return client.UploadString(url,method,new JavaScriptSerializer().Serialize(data));
        }
    }
    [WebMethod] public string AddJob(string token,string title,string description){return Send("POST","",token,new{title,description});}
    [WebMethod] public string UpdateJob(string token,int id,string title,string description){return Send("PUT","/"+id,token,new{title,description});}
    [WebMethod] public string DeleteJob(string token,int id){return Send("DELETE","/"+id,token,null);}
}
