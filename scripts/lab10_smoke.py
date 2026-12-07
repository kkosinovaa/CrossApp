"""Run against the local API in Development. Requires only Python 3."""
import json
from urllib.request import Request, urlopen
from urllib.error import HTTPError

BASE = "http://localhost:5080"


def call(method, path, expected, payload=None, raw=None):
    headers = {"Accept": "application/json, application/problem+json"}
    data = raw
    if payload is not None:
        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
    if data is not None:
        headers["Content-Type"] = "application/json"
    request = Request(BASE + path, data=data, headers=headers, method=method)
    try:
        response = urlopen(request, timeout=10)
    except HTTPError as exc:
        response = exc
    with response:
        status = response.code
        body = response.read().decode("utf-8")
        assert status == expected, f"{method} {path}: expected {expected}, got {status}: {body}"
        if status >= 400:
            assert "stackTrace" not in body and "System.Exception" not in body, body
        print(f"PASS {method} {path} -> {status}")
        return json.loads(body) if body else None, response.headers


def main():
    call("GET", "/health", 200)
    orders, _ = call("GET", "/api/orders", 200)
    assert isinstance(orders, list)
    expected = [o for o in orders if any("c-002" in s.lower() for s in
        [o["id"], o["customer"], *[v for line in o["lines"]
            for v in (line["productId"], line["productName"]) ]])]
    first, _ = call("GET", "/api/orders?page=1&pageSize=2&search=C-002", 200)
    second, _ = call("GET", "/api/orders?page=2&pageSize=2&search=C-002", 200)
    assert first["total"] == second["total"] == len(expected)
    assert first["items"] == expected[:2] and second["items"] == expected[2:4]
    invalid, _ = call("GET", "/api/orders?page=0&pageSize=101", 400)
    assert {"page", "pageSize"}.issubset(invalid["errors"])
    spec, _ = call("GET", "/openapi/v1.json", 200)
    for route, methods in {
        "/api/orders": {"get", "post"},
        "/api/orders/{id}": {"get", "put", "delete"},
        "/api/orders/{id}/total": {"get"},
    }.items():
        actual = next((v for k, v in spec["paths"].items() if k.rstrip("/") == route), {})
        assert methods.issubset(actual), (route, actual)
    data = {"customer": "C-SMOKE", "createdAt": "2026-12-07", "lines": [
        {"productId": "P-101", "productName": "Кава", "quantity": 2, "price": 120},
        {"productId": "P-102", "productName": "Чай", "quantity": 1, "price": 80},
    ]}
    created, headers = call("POST", "/api/orders", 201, data)
    path = "/api/orders/" + created["id"]
    assert headers["Location"] == path and created["total"] == 320
    try:
        found, _ = call("GET", path, 200)
        assert found == created
        updated = {**data, "lines": [
            {"productId": "P-101", "productName": "Кава", "quantity": 3, "price": 150}
        ]}
        result, _ = call("PUT", path, 200, updated)
        assert result["total"] == 450 and result["id"] == created["id"]
        repeated, _ = call("PUT", path, 200, updated)
        assert result == repeated
        total, _ = call("GET", path + "/total", 200)
        assert total["total"] == 450
        bad = {**updated, "lines": [{**updated["lines"][0], "productName": ""}]}
        errors, _ = call("PUT", path, 400, bad)
        assert "lines[0].productName" in errors["errors"]
        still, _ = call("GET", path, 200)
        assert still == result
        errors, _ = call("POST", "/api/orders", 400, {**data, "lines": []})
        assert "lines" in errors["errors"]
        call("POST", "/api/orders", 400, raw=b"")
        call("POST", "/api/orders", 400, raw=b"{")
        call("POST", "/api/orders", 400, {**updated, "lines": [
            {**updated["lines"][0], "quantity": "abc"}]})
        # SampleData includes a confirmed order; editing it must not reset its state.
        conflict, _ = call("PUT", "/api/orders/DEMO-003", 409, updated)
        assert conflict["status"] == 409 and conflict["title"] == "Порушення бізнес-правила"
    finally:
        call("DELETE", path, 204)
    call("GET", path, 404)
    call("DELETE", path, 404)
    print("All HTTP checks passed.")


if __name__ == "__main__":
    main()
