"""Run against a disposable local database with the development API on port 5010."""

import json, secrets, urllib.request, urllib.error


def call(path, code=200, body=None, token=None, method=None):
    req = urllib.request.Request(
        "http://127.0.0.1:5010/api/" + path,
        data=json.dumps(body).encode() if body is not None else None,
        method=method,
        headers={
            "Content-Type": "application/json",
            "Authorization": "Bearer " + (token or ""),
        },
    )
    try:
        response = urllib.request.urlopen(req, timeout=10)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        assert response.status == code, (path, response.status, code)
        data = response.read()
        if data and code < 300:
            return json.loads(data)


def account(role):
    password = secrets.token_hex(16)
    r = dict(
        email=secrets.token_hex(8) + "@example.invalid",
        password=password,
        confirmPassword=password,
        role=role,
    )
    call("register", 400, {**r, "role": "Admin"})
    call("register", 200, r)
    call("register", 409, r)
    call("login", 401, {**r, "password": "incorrect"})
    return call("login", 200, r)["token"]


if __name__ == "__main__":
    call("mine", 401)
    employer, other, user = account("Company"), account("Company"), account("User")
    post = {"title": "Test", "description": "Temporary"}
    call("jobs", 403, post, user)
    job = call("jobs", 201, post, employer)
    path = "jobs/" + str(job["id"])
    call(path, 404, post, other, "PUT")
    call(path, 200, post, employer, "PUT")
    call(path + "/apply", 400, {"portfolio": "http://example.invalid"}, user)
    call(path + "/apply", 400, {"note": "a" * 1501}, user)
    call(path + "/apply", 403, {}, employer)
    call(path + "/apply", 200, {}, user)
    call(path + "/apply", 409, {}, user)
    assert call("applicants", token=other) == []
    a = call("applicants", token=employer)[0]
    assert a["status"] == "Pending"
    decision = "applications/" + str(a["id"])
    call(decision, 404, {"status": "Accepted"}, other, "PUT")
    for state in ["Rejected", "Accepted"]:
        call(decision, 200, {"status": state}, employer, "PUT")
        assert call("mine", token=user)[0]["status"] == state
    call(path, 404, None, other, "DELETE")
    call(path, 204, None, employer, "DELETE")
    print("Job access, application and decision checks passed")

    email = secrets.token_hex(8) + "@example.invalid"
    password = secrets.token_hex(16)
    call(
        "register",
        200,
        dict(email=email, password=password, confirmPassword=password, role="User"),
    )
    for i in range(5):
        call("login", 401, dict(email=email.upper(), password="invalid-password"))
    call("login", 429, dict(email=email, password=password))
    print("Login cooldown and submission validation passed")
