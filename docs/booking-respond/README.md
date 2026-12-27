# Confirm or decline a booking (Konnet)

API: `POST api/product/booking/{id}/confirm` and `/decline` (Apartment Partner for their own apartment, or Admin).
Metadata: `01-konnet-partner-confirm-decline-booking.sql` (prepared, not run; has its own undo block).
Run it only after the API is deployed. Then republish Konnet.
