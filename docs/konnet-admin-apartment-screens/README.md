# Admin apartment screens (made in Studio's Design by AI)

Metadata for three Admin screens, as the Studio chat proposed them, written as an idempotent script.

| Screen | Where | Calls (Product API) |
|---|---|---|
| Apartment changes | Portal, Admin menu: `admin/apartment-changes` | GET `konnet/apartment-changes?status=attention`, POST `konnet/apartment-changes/{id}/review` (API PR 97) |
| Type column and Make Trusted / Make Standard buttons | The existing Admin field partner list | GET `konnet/partners`, PUT `FieldPartner/{id}/type` (API PR 96) |
| Approve apartments | Portal, Admin menu: `admin/apartment-approval` | GET `Apartments/pending`, POST `Apartments/{id}/approve` and `/reject` (API PR 96), with an empty `{}` body |

Order: run both migrations and deploy the API first, then `00-precheck.select.sql` (read-only), `01-...sql`, then publish Konnet. Undo: `02-...-revert.sql`, then publish. Only Admin can open the two new pages (a role access row on each feature).

## Expected counts (tested on a copy, 28 Dec 2026)
The copy: a rebuilt Konnet database with the pending updates (apartment-edit, brand and partner summary tiles, task list start, add apartment after save, seed events, role menus) and both migrations applied.

| | before | after 01 | after a second 01 |
|---|---|---|---|
| Features | 10 | 12 (+2) | 12 |
| Pages | 42 | 44 (+2) | 44 |
| Sections | 90 | 92 (+2) | 92 |
| Fields | 366 | 377 (+11: 5, 4, the partner Type and the Admin home tile) | 377 |
| Menu rows | 40 | 44 (+4: 2 Portal, 2 Mobile) | 44 |
| Role access rows | 36 | 38 (+2, Admin) | 38 |

Publish after 01: version with 12 features, 44 pages, 92 sections, 377 fields, 44 menu rows; only warning PAGES_OPEN_TO_ALL (onboarding pages). Admin's runtime context lists both features, their pages and menus. Field, Apartment and Brand Partner contexts list neither, and the two list APIs answer them 403. Revert then publish returns to 10 features, 42 pages, 90 sections, 366 fields, 40 menu rows; 01 again re-adds them.

The revert soft deletes what 01 added and deletes only the two Admin role access rows (a role access row has no soft delete, and one pointing at a deleted feature fails the publish check).
Mobile: both screens are in the Mobile Apartments category (the script stops with error 50008 if that category is missing), and the Admin home has an "Apartment changes, N to review" tile that opens the list. The revert removes both. Checked at 390 px as Admin: the menu lists Apartment changes and Approve apartments, and both screens, Approve/Reject and the partner Make Trusted/Make Standard buttons show.
