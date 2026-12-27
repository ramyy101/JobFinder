export interface Job {
  id: number;
  title: string;
  description: string;
  company: string;
  location: string;
  mode: string;
  level: string;
  employment: string;
  salary: string;
  skills: string;
  requirements: string;
}
export interface Application {
  id: number;
  jobId: number;
  title: string;
  email: string;
  note: string;
  portfolio: string;
  status: string;
}

export interface Session {
  token: string;
  role: "Company" | "User" | "Admin";
}
