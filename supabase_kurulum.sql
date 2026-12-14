-- SubGuard - Supabase tablo kurulumu (sürüm 2: ödeme dönemi, başlangıç tarihi, durum, ödeme yöntemi)
-- Supabase > SQL Editor > New query > yapıştır > Run
-- DİKKAT: Eski subscriptions tablosunu siler ve yeniden oluşturur.

drop table if exists public.subscriptions;

create table public.subscriptions (
  id uuid primary key,
  name text not null,
  category text not null,
  price numeric(10,2) not null check (price > 0),
  billing_period text not null default 'Aylık'
    check (billing_period in ('Aylık', '3 Aylık', '6 Aylık', 'Yıllık')),
  start_date timestamp not null,
  status text not null default 'Aktif'
    check (status in ('Aktif', 'Duraklatıldı', 'İptal edildi')),
  payment_method text not null default '',
  note text not null default '',
  created_at timestamp not null default now()
);

alter table public.subscriptions enable row level security;

-- Ders projesi: kullanıcı girişi olmadığı için anon rolüne izin veriliyor.
-- Gerçek bir uygulamada Supabase Auth ile giriş yapılır ve her kullanıcı sadece kendi satırlarını görür.
create policy "sub okuma"      on public.subscriptions for select to anon using (true);
create policy "sub ekleme"     on public.subscriptions for insert to anon with check (true);
create policy "sub guncelleme" on public.subscriptions for update to anon using (true) with check (true);
create policy "sub silme"      on public.subscriptions for delete to anon using (true);

grant select, insert, update, delete on public.subscriptions to anon;

-- Örnek veriler (fiyatlar örnektir)
insert into public.subscriptions (id, name, category, price, billing_period, start_date, status, payment_method, note, created_at) values
(gen_random_uuid(), 'Netflix',              'Eğlence',         229.99, 'Aylık',   '2026-01-17', 'Aktif',        'Garanti kartı',  'Standart paket',   '2026-01-17 10:00'),
(gen_random_uuid(), 'Amazon Prime',         'Eğlence',          69.90, 'Aylık',   '2026-02-23', 'Aktif',        'Garanti kartı',  '',                 '2026-02-23 20:15'),
(gen_random_uuid(), 'Disney+',              'Eğlence',         349.90, 'Aylık',   '2026-03-08', 'Duraklatıldı', 'Akbank kartı',   'Dizi bitince durdurdum', '2026-03-08 21:00'),
(gen_random_uuid(), 'YouTube Premium',      'Eğlence',          79.99, 'Aylık',   '2025-08-20', 'İptal edildi', 'Akbank kartı',   '',                 '2025-08-20 18:30'),
(gen_random_uuid(), 'Spotify',              'Müzik',            99.00, 'Aylık',   '2025-09-19', 'Aktif',        'Akbank kartı',   'Öğrenci indirimi', '2025-09-19 09:00'),
(gen_random_uuid(), 'Adobe Creative Cloud', 'Yazılım',        9999.00, 'Yıllık',  '2026-03-01', 'Aktif',        'Garanti kartı',  'Ders için',        '2026-03-01 14:00'),
(gen_random_uuid(), 'iCloud+ 200 GB',       'Bulut Depolama',   39.99, 'Aylık',   '2026-02-01', 'Aktif',        'Apple hesabı',   '',                 '2026-02-01 08:00'),
(gen_random_uuid(), 'Google One 100 GB',    'Bulut Depolama',  549.99, 'Yıllık',  '2025-12-20', 'Aktif',        'Google Play',    '',                 '2025-12-20 11:00'),
(gen_random_uuid(), 'Spor salonu',          'Spor',           4200.00, '3 Aylık', '2026-09-15', 'Aktif',        'Nakit',          'Kampüs yanındaki', '2026-09-15 07:30'),
(gen_random_uuid(), 'Ev interneti',         'Fatura',          549.90, 'Aylık',   '2025-05-10', 'Aktif',        'Otomatik ödeme', '100 Mbps',         '2025-05-10 12:00'),
(gen_random_uuid(), 'Telefon faturası',     'Fatura',          350.00, 'Aylık',   '2025-04-18', 'Aktif',        'Otomatik ödeme', '',                 '2025-04-18 12:00'),
(gen_random_uuid(), 'Duolingo Super',       'Eğitim',         1199.99, 'Yıllık',  '2026-06-28', 'Aktif',        'Google Play',    '',                 '2026-06-28 21:00');

-- Kontrol: 12 satır gelmeli
select count(*) from public.subscriptions;
