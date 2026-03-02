-- =============================================================================
-- Seed script for notifications-mockup
--
-- Populates: sending_identities, notifications, email_messages,
--            email_notifications, email_suppressions
--
-- application_id 00000000-0000-0000-0000-000000000000 matches the CSV file.
-- The five email_message_ids below exist in the CSV so delivery-event queries
-- will return real rows once the CSV import completes.
--
-- Run via: scripts/seed.sh  (handles DB connection automatically)
-- =============================================================================

-- ── Sending identities ────────────────────────────────────────────────────────

INSERT INTO sending_identities (
    sending_identity_id,
    application_id,
    external_tenant_id,
    type,
    address,
    display_name,
    verification_status,
    restriction_type,
    allowlist,
    blocklist,
    owner_id,
    created_at,
    updated_at
) VALUES
(
    'a1000000-0000-0000-0000-000000000001',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'EMAIL',
    'noreply@example.com',
    'No Reply',
    'VERIFIED',
    'NO_EXTERNAL',
    NULL,
    NULL,
    'seed-owner-001',
    NOW() AT TIME ZONE 'UTC',
    NOW() AT TIME ZONE 'UTC'
),
(
    'a1000000-0000-0000-0000-000000000002',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'EMAIL',
    'alerts@example.com',
    'Alerts Team',
    'VERIFIED',
    'BLOCKLIST',
    NULL,
    ARRAY['spam@blocked.com', 'abuse@blocked.com'],
    'seed-owner-001',
    NOW() AT TIME ZONE 'UTC',
    NOW() AT TIME ZONE 'UTC'
),
(
    'a1000000-0000-0000-0000-000000000003',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'EMAIL',
    'marketing@example.com',
    'Marketing',
    'PENDING',
    'ALLOWLIST',
    ARRAY['vip@customer.com', 'partner@business.com'],
    NULL,
    'seed-owner-002',
    NOW() AT TIME ZONE 'UTC',
    NOW() AT TIME ZONE 'UTC'
),
(
    'a1000000-0000-0000-0000-000000000004',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'SMS',
    '+12025550100',
    'SMS Alerts',
    'VERIFIED',
    'NO_EXTERNAL',
    NULL,
    NULL,
    'seed-owner-002',
    NOW() AT TIME ZONE 'UTC',
    NOW() AT TIME ZONE 'UTC'
),
(
    'a1000000-0000-0000-0000-000000000005',
    '00000000-0000-0000-0000-000000000000',
    NULL,
    'EMAIL',
    'transactional@example.com',
    'Transactional',
    'FAILED',
    'NO_EXTERNAL',
    NULL,
    NULL,
    'seed-owner-003',
    NOW() AT TIME ZONE 'UTC',
    NOW() AT TIME ZONE 'UTC'
)
ON CONFLICT (sending_identity_id) DO NOTHING;


-- ── Notifications ─────────────────────────────────────────────────────────────

INSERT INTO notifications (
    notification_id,
    application_id,
    external_tenant_id,
    subject,
    body,
    sending_identity_id,
    status,
    created_at,
    updated_at
) VALUES
(
    'b1000000-0000-0000-0000-000000000001',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'Your account statement is ready',
    '<p>Your monthly account statement for February 2026 is now available.</p>',
    'a1000000-0000-0000-0000-000000000001',
    'SUBMITTED',
    '2026-02-01 05:11:48+00',
    '2026-02-01 05:11:48+00'
),
(
    'b1000000-0000-0000-0000-000000000002',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'Security alert: new login detected',
    '<p>A new login to your account was detected from an unrecognised device.</p>',
    'a1000000-0000-0000-0000-000000000002',
    'SUBMITTED',
    '2026-02-01 05:11:51+00',
    '2026-02-01 05:11:51+00'
),
(
    'b1000000-0000-0000-0000-000000000003',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'Your order has shipped',
    '<p>Great news — your order #ORD-20260201-003 has shipped and is on its way.</p>',
    'a1000000-0000-0000-0000-000000000001',
    'SUBMITTED',
    '2026-02-01 05:12:04+00',
    '2026-02-01 05:12:04+00'
),
(
    'b1000000-0000-0000-0000-000000000004',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'Password reset request',
    '<p>Click the link below to reset your password. This link expires in 30 minutes.</p>',
    'a1000000-0000-0000-0000-000000000002',
    'SUBMITTED',
    '2026-02-01 05:12:23+00',
    '2026-02-01 05:12:23+00'
),
(
    'b1000000-0000-0000-0000-000000000005',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    'Welcome to the platform!',
    '<p>Welcome aboard. Your account has been successfully created.</p>',
    'a1000000-0000-0000-0000-000000000003',
    'SUBMITTED',
    '2026-02-01 05:33:01+00',
    '2026-02-01 05:33:01+00'
)
ON CONFLICT (notification_id) DO NOTHING;


-- ── Email messages ────────────────────────────────────────────────────────────
-- IDs match email_message_id values in the CSV so emailDeliveryEvents queries
-- return real delivery data for these notifications.

INSERT INTO email_messages (
    email_message_id,
    notification_id,
    from_address,
    to_address,
    subject,
    application_id,
    external_tenant_id,
    created_at,
    updated_at
) VALUES
(
    '3d7fb1a9-e393-431e-a235-9a43912788c6',
    'b1000000-0000-0000-0000-000000000001',
    'noreply@example.com',
    'customer1@recipient.com',
    'Your account statement is ready',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:11:48+00',
    '2026-02-01 05:11:48+00'
),
(
    '96dc4f73-492b-4fcc-92c9-b9da288606ec',
    'b1000000-0000-0000-0000-000000000002',
    'alerts@example.com',
    'customer2@recipient.com',
    'Security alert: new login detected',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:11:51+00',
    '2026-02-01 05:11:51+00'
),
(
    '912ef659-1f0c-4128-b88c-f499052144a6',
    'b1000000-0000-0000-0000-000000000003',
    'noreply@example.com',
    'customer3@recipient.com',
    'Your order has shipped',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:12:04+00',
    '2026-02-01 05:12:04+00'
),
(
    'f9a5b59c-970e-47a0-996e-c3d3f074396a',
    'b1000000-0000-0000-0000-000000000004',
    'alerts@example.com',
    'customer4@recipient.com',
    'Password reset request',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:12:23+00',
    '2026-02-01 05:12:23+00'
),
(
    '635fe2aa-77fc-4289-9150-2934509b0a1d',
    'b1000000-0000-0000-0000-000000000005',
    'marketing@example.com',
    'customer5@recipient.com',
    'Welcome to the platform!',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:33:01+00',
    '2026-02-01 05:33:01+00'
)
ON CONFLICT (email_message_id) DO NOTHING;


-- ── Email notifications ───────────────────────────────────────────────────────

INSERT INTO email_notifications (
    email_notification_id,
    notification_id,
    email_message_id,
    to_address,
    from_address,
    subject,
    status,
    application_id,
    external_tenant_id,
    created_at,
    updated_at
) VALUES
(
    'c1000000-0000-0000-0000-000000000001',
    'b1000000-0000-0000-0000-000000000001',
    '3d7fb1a9-e393-431e-a235-9a43912788c6',
    'customer1@recipient.com',
    'noreply@example.com',
    'Your account statement is ready',
    'DELIVERYDELAY',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:11:48+00',
    '2026-02-01 05:11:48+00'
),
(
    'c1000000-0000-0000-0000-000000000002',
    'b1000000-0000-0000-0000-000000000002',
    '96dc4f73-492b-4fcc-92c9-b9da288606ec',
    'customer2@recipient.com',
    'alerts@example.com',
    'Security alert: new login detected',
    'DELIVERYDELAY',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:11:51+00',
    '2026-02-01 05:11:51+00'
),
(
    'c1000000-0000-0000-0000-000000000003',
    'b1000000-0000-0000-0000-000000000003',
    '912ef659-1f0c-4128-b88c-f499052144a6',
    'customer3@recipient.com',
    'noreply@example.com',
    'Your order has shipped',
    'DELIVERYDELAY',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:12:04+00',
    '2026-02-01 05:12:04+00'
),
(
    'c1000000-0000-0000-0000-000000000004',
    'b1000000-0000-0000-0000-000000000004',
    'f9a5b59c-970e-47a0-996e-c3d3f074396a',
    'customer4@recipient.com',
    'alerts@example.com',
    'Password reset request',
    'COMPLAINT',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:12:23+00',
    '2026-02-01 05:12:23+00'
),
(
    'c1000000-0000-0000-0000-000000000005',
    'b1000000-0000-0000-0000-000000000005',
    '635fe2aa-77fc-4289-9150-2934509b0a1d',
    'customer5@recipient.com',
    'marketing@example.com',
    'Welcome to the platform!',
    'DELIVERYDELAY',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 05:33:01+00',
    '2026-02-01 05:33:01+00'
)
ON CONFLICT (email_notification_id) DO NOTHING;


-- ── Email suppressions ────────────────────────────────────────────────────────

INSERT INTO email_suppressions (
    email_suppression_id,
    email_address,
    reason,
    application_id,
    external_tenant_id,
    created_at
) VALUES
(
    'd1000000-0000-0000-0000-000000000001',
    'bounced@example.com',
    'BOUNCE',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 06:00:00+00'
),
(
    'd1000000-0000-0000-0000-000000000002',
    'complaint@example.com',
    'COMPLAINT',
    '00000000-0000-0000-0000-000000000000',
    'tenant-seed',
    '2026-02-01 07:00:00+00'
),
(
    'd1000000-0000-0000-0000-000000000003',
    'optout@example.com',
    'MANUAL',
    '00000000-0000-0000-0000-000000000000',
    NULL,
    '2026-02-01 08:00:00+00'
)
ON CONFLICT (email_suppression_id) DO NOTHING;
