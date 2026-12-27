import { bootstrapApplication } from "@angular/platform-browser";
import { provideHttpClient } from "@angular/common/http";
import { Jobs } from "./jobs.component";
bootstrapApplication(Jobs, { providers: [provideHttpClient()] });
