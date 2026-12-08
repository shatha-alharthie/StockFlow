# HTTP API contracts

All paths begin with `/api`. Public IDs are decimal strings: 6 digits for warehouses, products, inventory, reservations and transfers; 9 digits for users and inventory movements. Cities use a city code. All business mutations require an `Idempotency-Key` header (1–64 ASCII letters, numbers, `. _ : / -`). IDs in routes come from prior operation responses or the catalog/inventory listing. The SQL procedure's `PublicID` field is serialized as `publicID` by ASP.NET Core; JSON binding is case insensitive. City save returns the city code in this field. Dates are UTC and responses contain no internal database IDs.

| Method | Route | SQL procedure (api schema) | Role |
|---|---|---|---|
| POST | /inventory/movements | SP_Inventory_Move | Manager / Operator |
| DELETE | /inventory/{inventoryPublicId} | SP_Inventory_SoftDelete | Manager |
| GET | /inventory | SP_Inventory_List | All |
| GET | /inventory/movements | SP_InventoryMovements_List | All |
| POST | /reservations | SP_Reservations_Create | Manager / Operator |
| POST | /reservations/{reservationPublicId}/resolve | SP_Reservations_Resolve | Manager / Operator |
| GET | /reservations | SP_Reservations_List | All |
| POST | /transfers | SP_Transfers_Create | Manager / Operator |
| POST | /transfers/{transferPublicId}/send | SP_Transfers_Send | Manager / Operator |
| POST | /transfers/{transferPublicId}/receive | SP_Transfers_Receive | Manager / Operator |
| POST | /transfers/{transferPublicId}/cancel | SP_Transfers_Cancel | Manager / Operator |
| GET | /transfers/{transferPublicId} | SP_Transfers_Get | All |
| PUT | /catalog/cities | SP_Cities_Save | Manager |
| POST | /catalog/products | SP_Products_Save | Manager |
| PUT | /catalog/products/{productPublicId} | SP_Products_Save | Manager |
| POST | /catalog/warehouses | SP_Warehouses_Save | Manager |
| PUT | /catalog/warehouses/{warehousePublicId} | SP_Warehouses_Save | Manager |
| PATCH | /catalog/products/{productPublicId}/active | SP_Products_SetActive | Manager |
| PATCH | /catalog/warehouses/{warehousePublicId}/active | SP_Warehouses_SetActive | Manager |
| GET | /catalog | SP_Catalog_List | All |
| POST | /users | SP_Users_Create | Manager |
| PATCH | /users/{userPublicId}/active | SP_Users_SetActive | Manager |
| PUT | /users/{userPublicId}/warehouses/{warehousePublicId} | SP_UserWarehouses_Set | Manager |
| POST | /auth/login | SP_Auth_GetCredentials + SP_Auth_CreateSession | Anonymous |
| POST | /auth/refresh | SP_Auth_RotateSession | Anonymous |
| POST | /auth/logout | SP_Auth_RevokeSession | Authenticated |

**Manager** = InventoryManager. Operators are scoped to assigned warehouses by SQL; viewers have global read access as specified by the existing database procedures. Pagination uses `offset` (default 0), `pageSize` (default 50, max 200); inventory/movements support `warehousePublicId`, `productPublicId` filters, movements also support `fromUtc`, `toUtc` (exclusive), reservations support `status`.

### Examples

- Login: `{ "username": "your-manager", "password": "your-password" }`
- Move stock: `{ "warehousePublicId": "<id>", "productPublicId": "<id>", "movementType": "Inbound", "quantity": 100, "reason": "Initial stock" }`
- Reserve: `{ "inventoryPublicId": "<id>", "orderReference": "ORDER-001", "quantity": 30 }` (optional `requestingWarehousePublicId`).
- Resolve: `{ "resolution": "Fulfilled" }` or `Cancelled`.
- Transfer: `{ "sourceWarehousePublicId": "<id>", "destinationWarehousePublicId": "<id>", "items": [{ "productPublicId": "<id>", "quantity": 40 }] }`.
- Receive: `{ "productPublicId": "<id>", "quantity": 15 }`.
- Refresh/logout: `{ "refreshToken": "<token>" }`.

HTTP status codes: 200 successful operation/read; 204 logout; 400 invalid request; 401 invalid authentication; 403 forbidden; 404 missing entity; 409 stock/state/duplicate/idempotency conflict; 429 rate-limited; 503 transient database contention. Retry business writes using the same idempotency key, never blindly replay session rotation if the response was lost.

New user passwords must contain at least 12 characters, fit within 72 UTF-8 bytes and contain no NUL. With the v3 schema, reusing an already-rotated refresh token revokes that login session family; refresh requests for the same session must be serialized. Existing PBKDF2 login credentials remain supported.
