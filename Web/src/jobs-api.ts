import { inject, Injectable } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { firstValueFrom } from "rxjs";
@Injectable({ providedIn: "root" })
export class JobsApi {
  private readonly http = inject(HttpClient);
  token = "";
  call<T = unknown>(method: string, path: string, body?: unknown) {
    return firstValueFrom(
      this.http.request<T>(method, "/api/" + path, {
        body,
        headers: this.token ? { Authorization: "Bearer " + this.token } : {},
      }),
    );
  }
}
