-- ============================================
-- Medical Provider Directory - Seed Data
-- Run after schema creation
-- ============================================

-- Default admin user (password: ChangeMe123!)
-- BCrypt hash for ChangeMe123!
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'admin@example.com')
INSERT INTO Users (Email, PasswordHash, Role, Name)
VALUES ('admin@example.com', '$2a$10$gWQGX7BoJHJvfXy1SfV.AuPOLCfQmXn.LwOmGNqBzKKTTH3sNyAr2', 'super_admin', 'System Admin');

-- Specialty groups
MERGE INTO Specialties AS target
USING (VALUES
    ('PRIMARY_CARE', 'Primary Care', 'Family doctors, internal medicine, general practice', N'🩺', 'warm family clinic exam room', 'stethoscope, blood pressure cuff, family photos on wall', 'warm greens and earth tones', 'welcoming, trusted family doctor feel'),
    ('PEDIATRICS', 'Pediatrics', 'Children''s doctors', N'👶', 'bright colorful children''s exam room', 'fun stethoscope, toys, children''s artwork on walls', 'bright sky blue, cheerful primary colors', 'playful, gentle, child-friendly'),
    ('OBGYN', 'Women''s Health', 'OB/GYN, women''s health specialists', N'🤰', 'modern comfortable women''s health clinic', 'ultrasound machine in background, soft lighting, plant', 'soft pinks, lavender, calming tones', 'caring, supportive, empowering'),
    ('SURGERY_ORTHO', 'Surgery & Orthopedics', 'Surgeons, orthopedic surgeons', N'🔬', 'modern surgical consultation office', 'anatomical models, X-ray images on lightbox', 'professional blues, clean whites', 'confident, skilled, reassuring'),
    ('CARDIOLOGY', 'Cardiology', 'Heart specialists', N'❤️', 'cardiology consultation room', 'heart model, EKG machine, heart monitor display', 'deep reds, professional navy', 'expert, caring, attentive'),
    ('MENTAL_HEALTH', 'Mental Health', 'Psychiatrists, therapists, counselors', N'🧠', 'warm comfortable therapy office', 'comfortable chairs, soft lighting, bookshelf, plant', 'calming greens, warm earth tones, soft blues', 'calm, empathetic, safe, non-judgmental'),
    ('DENTISTRY', 'Dentistry', 'Dentists, dental hygienists', N'🦷', 'modern friendly dental office', 'dental mirror, tooth model, bright overhead light', 'clean whites, fresh mint greens', 'friendly, gentle, modern, clean'),
    ('PHYSICAL_THERAPY', 'Physical Therapy', 'Physical therapists, occupational therapists', N'🏃', 'bright physical therapy gym', 'exercise bands, therapy ball, mat, balance equipment', 'energetic oranges, active blues', 'encouraging, active, supportive, motivating'),
    ('RADIOLOGY', 'Radiology', 'Radiologists, imaging technologists', N'📡', 'modern radiology reading room', 'multiple screens with X-ray images, darkened room', 'cool blues, tech grays, screen glow', 'analytical, precise, technical expertise'),
    ('NURSING', 'Nursing', 'Nurse practitioners, RNs, CNSs', N'👩‍⚕️', 'hospital nursing station or clinic room', 'clipboard, stethoscope, medication cart, patient chart', 'caring blues, compassionate purples', 'compassionate, dedicated, hands-on care'),
    ('PHARMACY', 'Pharmacy', 'Pharmacists', N'💊', 'modern pharmacy counter', 'prescription bottles, medication shelves, computer', 'professional whites, pharmacy greens', 'knowledgeable, careful, helpful, accessible'),
    ('EMERGENCY', 'Emergency Medicine', 'Emergency medicine physicians', N'🚑', 'emergency department entrance or triage area', 'medical equipment, scrubs, emergency signage', 'urgent reds, clinical whites, alert yellows', 'ready, capable, calm under pressure'),
    ('ORGANIZATION', 'Healthcare Organization', 'Healthcare facilities, medical groups', N'🏥', 'modern healthcare facility exterior or lobby', 'building facade, reception desk, welcome area', 'professional blues, trust-building greens', 'professional, welcoming, institutional trust')
) AS source ([Key], Name, Description, Icon, Setting, Props, Colors, Mood)
ON target.[Key] = source.[Key]
WHEN MATCHED THEN UPDATE SET
    Name = source.Name, Description = source.Description, Icon = source.Icon,
    Setting = source.Setting, Props = source.Props, Colors = source.Colors, Mood = source.Mood
WHEN NOT MATCHED THEN INSERT ([Key], Name, Description, Icon, Setting, Props, Colors, Mood)
VALUES (source.[Key], source.Name, source.Description, source.Icon, source.Setting, source.Props, source.Colors, source.Mood);

-- Default settings
MERGE INTO Settings AS target
USING (VALUES
    ('image_target_width', '400', 'Target width for processed images'),
    ('image_target_height', '300', 'Target height for processed images'),
    ('prompt_template', 'friendly_cartoon_v1', 'Default prompt template'),
    ('items_per_page', '20', 'Default pagination size')
) AS source ([Key], Value, Description)
ON target.[Key] = source.[Key]
WHEN NOT MATCHED THEN INSERT ([Key], Value, Description) VALUES (source.[Key], source.Value, source.Description);

GO
PRINT 'Seed data inserted successfully.';
