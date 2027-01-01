#![windows_subsystem = "windows"]
use chrono::{Datelike, Local, TimeZone};
use eframe::egui::*;
use std::{
    io::{self, BufRead},
    time::Duration,
};

const WHITE: Color32 = Color32::from_rgb(248, 247, 255);
const LILAC: Color32 = Color32::from_rgb(192, 168, 255);
const DIM: Color32 = Color32::from_rgb(173, 174, 202);
fn rgb(n: u32) -> Color32 {
    Color32::from_rgb((n >> 16) as u8, (n >> 8) as u8, n as u8)
}
fn text(p: &Painter, at: Pos2, s: &str, size: f32, c: Color32) {
    p.text(at, Align2::LEFT_CENTER, s, FontId::proportional(size), c);
}
fn bold(p: &Painter, pt: Pos2, label: &str, size: f32, c: Color32) {
    p.text(
        pt,
        Align2::LEFT_CENTER,
        label,
        FontId::new(size, FontFamily::Name("bold".into())),
        c,
    );
}

// Bake the atmosphere, banded surface and tilted rings once. Only starlight animates.
fn orbit() -> ColorImage {
    let mut img = ColorImage::new([1600, 1000], Color32::BLACK);
    let mut seed = 163u32;
    for (i, pixel) in img.pixels.iter_mut().enumerate() {
        let x = ((i % 1600) as f32 - 1190.) / 238.;
        let y = ((i / 1600) as f32 - 500.) / 238.;
        let u = x * 0.934 + y * (-0.357);
        let v = x * 0.357 + y * 0.934;
        let d = x.hypot(y);
        seed = seed.wrapping_mul(1664525).wrapping_add(1013904223);
        let noise = (seed >> 16) as f32 / 65536.;
        let glow = 0.32 * (-0.68 * d * d).exp() + 0.33 * (-4. * (d - 1.).abs()).exp();
        let mut col = [22. + 145. * glow, 19. + 78. * glow, 47. + 290. * glow];
        if noise > 0.9993 {
            col = [172., 162., 230.];
        }
        if d < 1. {
            let z = (1. - d * d).sqrt();
            let lat = v + 0.21 * z + 0.01 * (u * 10. + v * 19.).sin();
            let bands = 0.05 * (lat * 42.).sin()
                + 0.03 * (lat * 115.).sin()
                + 0.024 * (lat * 257.).cos()
                + 0.11 * (lat * 10.).sin();
            let light = (-0.53 * x - 0.85 * y + 0.12 * z).max(0.);
            let rim = (1. - z).powi(4);
            let f = (light * (0.77 + bands) + 0.34 * rim).max(0.);
            col = [
                25. + 158. * f + 85. * f * f,
                14. + 95. * f + 145. * f * f,
                62. + 244. * f + 65. * rim,
            ];
        }
        let ring = u.hypot(v * 5.);
        if (d >= 1. || v > 0.) && (1.19..2.27).contains(&ring) {
            let a = (0.5 + 0.3 * (ring * 27.).sin() + 0.14 * (ring * 256.).cos() + noise * 0.14)
                * if (1.78..1.87).contains(&ring) {
                    0.09
                } else if ring > 2.08 {
                    0.32
                } else {
                    1.
                };
            for k in 0..3 {
                col[k] += ([219., 187., 255.][k] - col[k]) * a;
            }
        }
        let mask = ((x + 2.75) * 0.72).clamp(0., 1.);
        let channel = |k: usize| {
            ([23., 20., 46.][k] * (1. - mask) + mask * col[k] + (noise - 0.5) * 5.) as u8
        };
        *pixel = Color32::from_rgb(channel(0), channel(1), channel(2));
    }
    img
}
fn icon(p: &Painter, c: Pos2, n: usize) {
    let pen = Stroke::new(1.8_f32, [LILAC, rgb(0x72dacf), rgb(0x93baff)][n]);
    let line = |a, b| {
        p.line_segment([c + a, c + b], pen);
    };
    match n {
        0 => {
            for y in [-6., 0., 6.] {
                line(vec2(-10., y), vec2(0., y + 5.));
                line(vec2(0., y + 5.), vec2(10., y));
            }
            line(vec2(-10., -6.), vec2(0., -11.));
            line(vec2(0., -11.), vec2(10., -6.));
        }
        1 => {
            p.circle_stroke(c, 10., pen);
            p.add(Shape::ellipse_stroke(c, vec2(4., 10.), pen));
            line(vec2(-10., 0.), vec2(10., 0.));
        }
        _ => {
            for x in [-6., 6.] {
                for y in [-6., 6.] {
                    p.rect_stroke(
                        Rect::from_center_size(c + vec2(x, y), vec2(8., 8.)),
                        2,
                        pen,
                        StrokeKind::Middle,
                    );
                }
            }
        }
    }
}
struct Home {
    sky: TextureHandle,
    logo: TextureHandle,
    profile: String,
    games: Vec<String>,
    library: bool,
    still: bool,
}
impl Home {
    fn finish(&mut self, ctx: &Context, code: i32) {
        ACTION.store(code, Ordering::Relaxed);
        ctx.send_viewport_cmd(ViewportCommand::Close);
    }
}
impl eframe::App for Home {
    fn update(&mut self, ctx: &Context, _: &mut eframe::Frame) {
        let now = Local::now();
        let target = Local
            .with_ymd_and_hms(now.year() + 1, 1, 1, 0, 0, 0)
            .earliest()
            .unwrap();
        let s = target.timestamp() - now.timestamp();
        if s <= 15
            || (now.ordinal() == 1
                && now.timestamp()
                    - Local
                        .with_ymd_and_hms(now.year(), 1, 1, 0, 0, 0)
                        .earliest()
                        .unwrap()
                        .timestamp()
                    < 12)
        {
            self.finish(ctx, 14);
            return;
        }
        ctx.request_repaint_after(Duration::from_millis(if self.still || self.library {
            500
        } else {
            33
        }));
        CentralPanel::default()
            .frame(Frame::NONE.fill(rgb(0x0c0d14)).inner_margin(24))
            .show(ctx, |ui| {
                let bounds = ui.max_rect();
                let r = Rect::from_center_size(
                    bounds.center(),
                    vec2(
                        bounds.width(),
                        bounds.height().min(226. + bounds.width() * 0.625),
                    ),
                );
                let at = |x, y| r.min + vec2(x, y);
                let box_at = |x, y, w, h| Rect::from_min_size(at(x, y), vec2(w, h));
                let w = r.width();
                let p = ui.painter().clone();
                p.image(
                    self.logo.id(),
                    box_at(0., 0., 40., 40.),
                    Rect::from_min_max(Pos2::ZERO, pos2(1., 1.)),
                    WHITE,
                );
                bold(&p, at(50., 20.), "Ryven", 26., WHITE);
                for (i, label) in ["Home", "Games"].iter().enumerate() {
                    let x = 175. + i as f32 * 86.;
                    let active = self.library == (i == 1);
                    if ui
                        .put(
                            box_at(x, 0., 82., 40.),
                            Button::new(RichText::new(*label).size(16.).color(if active {
                                LILAC
                            } else {
                                DIM
                            }))
                            .frame(false),
                        )
                        .clicked()
                    {
                        self.library = i == 1;
                    }
                    if active {
                        p.rect_filled(box_at(x + 20., 39., 42., 2.), 1, LILAC);
                    }
                }
                let clock = box_at(w - 254., 1., 254., 38.);
                p.rect_filled(clock, 19, rgb(0x1b172c));
                p.circle_filled(clock.left_center() + vec2(17., 0.), 3.5, LILAC);
                bold(
                    &p,
                    clock.left_center() + vec2(29., -1.),
                    &format!("New Year {}", target.year()),
                    14.,
                    LILAC,
                );
                p.text(
                    clock.right_center() - vec2(15., 0.),
                    Align2::RIGHT_CENTER,
                    format!(
                        "{}d {:02}:{:02}:{:02}",
                        s / 86400,
                        s / 3600 % 24,
                        s / 60 % 60,
                        s % 60
                    ),
                    FontId::monospace(14.),
                    WHITE,
                );
                if self.library {
                    bold(&p, at(0., 100.), "Game shortcuts", 30., WHITE);
                    if ui
                        .put(
                            box_at(w - 136., 80., 136., 40.),
                            Button::new("Dashboard").corner_radius(12),
                        )
                        .clicked()
                    {
                        self.finish(ctx, 12);
                    }
                    if self.games.is_empty() {
                        text(
                            &p,
                            at(0., 156.),
                            "Add a game in the dashboard to launch it here.",
                            18.,
                            DIM,
                        );
                    }
                    let mut action = None;
                    ui.scope_builder(
                        UiBuilder::new().max_rect(Rect::from_min_max(at(0., 140.), r.max)),
                        |ui| {
                            ScrollArea::vertical().show(ui, |ui| {
                                for (i, g) in self.games.iter().enumerate() {
                                    Frame::NONE
                                        .fill(rgb(0x171821))
                                        .corner_radius(14)
                                        .inner_margin(12)
                                        .show(ui, |ui| {
                                            ui.set_min_width(ui.available_width());
                                            ui.horizontal(|ui| {
                                                if ui
                                                    .add_sized(
                                                        [95., 44.],
                                                        Button::new(
                                                            RichText::new("Play")
                                                                .color(rgb(0x17112e)),
                                                        )
                                                        .fill(LILAC)
                                                        .corner_radius(10),
                                                    )
                                                    .clicked()
                                                {
                                                    action = Some(100 + i as i32 * 2);
                                                }
                                                if ui
                                                    .add_sized(
                                                        [95., 44.],
                                                        Button::new("Servers").corner_radius(10),
                                                    )
                                                    .clicked()
                                                {
                                                    action = Some(101 + i as i32 * 2);
                                                }
                                                ui.label(RichText::new(g).size(18.));
                                            });
                                        });
                                }
                            });
                        },
                    );
                    if let Some(code) = action {
                        self.finish(ctx, code);
                    }
                    return;
                }
                let h = r.height() - 226.;
                let hero = box_at(0., 65., w, h);
                let half = h * 0.8 / w;
                let uv = Rect::from_min_max(pos2(0., 0.5 - half), pos2(1., 0.5 + half));
                Image::new(&self.sky)
                    .uv(uv)
                    .corner_radius(22)
                    .paint_at(ui, hero);
                let time = if self.still {
                    0.
                } else {
                    ctx.input(|i| i.time as f32)
                };
                for i in 1..60 {
                    let n = i as f32;
                    let pt = hero.lerp_inside(vec2(
                        0.04 + 0.92 * (n * 0.618).fract(),
                        0.06 + 0.88 * (n * 0.377).fract(),
                    ));
                    if pt.x < hero.left() + w * 0.41
                        || (pt.x - hero.left() - w * 0.744).hypot(pt.y - hero.center().y)
                            < w * 0.155
                    {
                        continue;
                    }
                    let a = 0.5 + 0.5 * (time * 1.5 + n * 13.).sin();
                    let c = Color32::from_white_alpha((80. + 155. * a) as u8);
                    p.circle_filled(pt, 0.65 + a * 0.75, c);
                    if i % 6 == 0 {
                        for axis in [Vec2::X, Vec2::Y] {
                            p.line_segment(
                                [pt - axis * (2. + 3. * a), pt + axis * (2. + 3. * a)],
                                Stroke::new(1_f32, c),
                            );
                        }
                    }
                }
                let x = 0.048 * w;
                let y = 65. + h / 2.;
                bold(
                    &p,
                    at(x, y - 91.),
                    "W I N T E R    E D I T I O N",
                    13.,
                    LILAC,
                );
                bold(&p, at(x - 3., y - 48.), "Roblox", 56., WHITE);
                p.with_clip_rect(box_at(x, y - 8., w * 0.4, 30.)).text(
                    at(x, y + 9.),
                    Align2::LEFT_CENTER,
                    &self.profile,
                    FontId::proportional(17.),
                    DIM,
                );
                let play = box_at(x, y + 53., 183., 52.);
                if ui
                    .put(
                        play,
                        Button::new(
                            RichText::new("▶    Play Roblox")
                                .size(18.)
                                .color(rgb(0x17112e)),
                        )
                        .fill(WHITE)
                        .corner_radius(14),
                    )
                    .on_hover_cursor(CursorIcon::PointingHand)
                    .clicked()
                {
                    self.finish(ctx, 10);
                }
                let base = h + 87.;
                let third = (w - 28.) / 3.;
                for (i, (title, desc, code)) in [
                    ("Studio", "Create experiences", 11),
                    ("Servers", "Browse live servers", 13),
                    ("Dashboard", "Manage settings", 12),
                ]
                .iter()
                .enumerate()
                {
                    let card = box_at(i as f32 * (third + 14.), base, third, 98.);
                    let response = ui
                        .put(
                            card,
                            Button::new(*title).fill(rgb(0x181923)).corner_radius(17),
                        )
                        .on_hover_cursor(CursorIcon::PointingHand);
                    p.rect_filled(
                        card,
                        17,
                        if response.hovered() {
                            rgb(0x252537)
                        } else {
                            rgb(0x171821)
                        },
                    );
                    p.rect_stroke(
                        card,
                        17,
                        Stroke::new(
                            1_f32,
                            if response.hovered() {
                                LILAC
                            } else {
                                rgb(0x292a37)
                            },
                        ),
                        StrokeKind::Inside,
                    );
                    let center = card.left_center() + vec2(32., 0.);
                    p.rect_filled(
                        Rect::from_center_size(center, vec2(40., 40.)),
                        12,
                        [rgb(0x332747), rgb(0x193537), rgb(0x202e46)][i],
                    );
                    icon(&p, center, i);
                    bold(&p, center + vec2(33., -12.), title, 18., WHITE);
                    text(
                        &p,
                        center + vec2(33., 13.),
                        desc,
                        if third < 220. { 13. } else { 14. },
                        DIM,
                    );
                    if response.clicked() {
                        self.finish(ctx, *code);
                    }
                }
                text(
                    &p,
                    at(2., base + 130.),
                    concat!("Ryven  ", env!("CARGO_PKG_VERSION")),
                    14.,
                    DIM,
                );
                if ui
                    .put(
                        box_at(w - 120., base + 115., 120., 30.),
                        Button::new(RichText::new("Classic menu  ↗").color(DIM).size(14.))
                            .frame(false),
                    )
                    .clicked()
                {
                    self.finish(ctx, 14);
                }
            });
    }
}

use std::sync::atomic::{AtomicI32, Ordering};
static ACTION: AtomicI32 = AtomicI32::new(0);
fn main() {
    let mut lines = io::stdin().lock().lines().map_while(Result::ok);
    let profile = lines.next().unwrap_or_default();
    let games = lines.collect();
    let still = std::env::args().any(|a| a == "--still");
    let icon =
        eframe::icon_data::from_png_bytes(include_bytes!("../../Images/Ryven_Icon.png")).unwrap();
    let logo =
        ColorImage::from_rgba_unmultiplied([icon.width as usize, icon.height as usize], &icon.rgba);
    let options = eframe::NativeOptions {
        viewport: ViewportBuilder::default()
            .with_icon(icon)
            .with_inner_size([900., 610.])
            .with_min_inner_size([680., 520.]),
        centered: true,
        ..Default::default()
    };
    if eframe::run_native(
        "Ryven",
        options,
        Box::new(move |cc| {
            let mut fonts = FontDefinitions::default();
            let mut bold_fonts = fonts.families[&FontFamily::Proportional].clone();
            if let Ok(data) = std::fs::read("C:/Windows/Fonts/segoeuib.ttf") {
                fonts
                    .font_data
                    .insert("heading".into(), FontData::from_owned(data).into());
                bold_fonts.insert(0, "heading".into());
            }
            fonts
                .families
                .insert(FontFamily::Name("bold".into()), bold_fonts);
            cc.egui_ctx.set_fonts(fonts);
            let sky = cc
                .egui_ctx
                .load_texture("Orbit", orbit(), TextureOptions::LINEAR);
            let logo = cc
                .egui_ctx
                .load_texture("Ryven", logo, TextureOptions::LINEAR);
            Ok(Box::new(Home {
                sky,
                logo,
                profile,
                games,
                library: false,
                still,
            }))
        }),
    )
    .is_err()
    {
        std::process::exit(14);
    }
    std::process::exit(ACTION.load(Ordering::Relaxed));
}
