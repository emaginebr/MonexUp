# Contrato de migração — React-Bootstrap / classes Bootstrap → Tailwind 4

Contrato interno de UI (o frontend não expõe API). Toda tela migrada segue este mapa.

## Componentes (`src/Components/ui/`, padrão shadcn/ui)

| React-Bootstrap | Substituto | Base |
|---|---|---|
| `Container` | `<div className="mx-auto w-full max-w-7xl px-4">` (`container-fluid` → sem `max-w`) | Tailwind |
| `Row` / `Col md={n}` | `<div className="flex flex-wrap -mx-3">` / `<div className="w-full md:w-{n}/12 px-3">` ou `grid grid-cols-12 gap-6` + `col-span-12 md:col-span-n` | Tailwind |
| `Button variant` | `ui/button.tsx` (`variant`: default/secondary/outline/ghost/destructive/link; `size`) | cva |
| `Form.Group/Label/Control/Select/Check/Text` | `ui/input.tsx`, `ui/label.tsx`, `ui/select.tsx` (nativo), `ui/checkbox.tsx` (nativo), `ui/textarea.tsx`; texto de ajuda `text-sm text-muted-foreground` | Tailwind |
| `InputGroup` / `InputGroup.Text` | `ui/input-group.tsx` (`flex` + addon) | Tailwind |
| `Modal` (+ Header/Title/Body/Footer) | `ui/dialog.tsx` (Radix Dialog): `Dialog`, `DialogContent`, `DialogHeader`, `DialogTitle`, `DialogFooter`; `show`/`onHide` → `open`/`onOpenChange` | Radix |
| `Navbar` / `Nav` / `Navbar.Toggle/Collapse` | `ui/navbar.tsx` (estado local, `md:flex` / `hidden`, botão hambúrguer com `aria-expanded`) | Tailwind |
| `NavDropdown` / `.Item` / `.Divider` | `ui/dropdown-menu.tsx` (`@radix-ui/react-dropdown-menu`) | Radix |
| `Card` (+ Header/Body/Title/Text) | `ui/card.tsx` existente (`Card`, `CardHeader`, `CardContent`, `CardTitle`, `CardDescription`, `CardFooter`) | Tailwind |
| `Table` (striped/hover/responsive) | `ui/table.tsx` + wrapper `overflow-x-auto` | Tailwind |
| `Pagination` | `ui/pagination.tsx` (`nav aria-label` + botões) | Tailwind |
| `Toast` / `ToastContainer` | `sonner` (`<Toaster />` no App, `toast.success/error`) — skill `react-alert` | sonner |
| `Spinner` | ícone `Loader2` (`lucide-react`) `animate-spin` | lucide |
| `Alert variant` | `ui/alert.tsx` (variantes info/success/warning/destructive) | cva |
| `Badge` | `ui/badge.tsx` existente | cva |

## Classes utilitárias

| Bootstrap | Tailwind |
|---|---|
| `d-flex` / `d-none` / `d-block` / `d-md-flex` | `flex` / `hidden` / `block` / `md:flex` |
| `justify-content-between/center/end` | `justify-between/center/end` |
| `align-items-center` | `items-center` |
| `flex-column` / `flex-wrap` / `gap-n` | `flex-col` / `flex-wrap` / `gap-{n*1}` |
| `m{t,b,s,e,x,y}-{0..5}` | `m{t,b,l,r,x,y}-{0,1,2,4,6,12}` (0→0, 1→1, 2→2, 3→4, 4→6, 5→12) |
| `p{...}-{0..5}` | mesma escala com `p` |
| `ms-auto` / `me-auto` | `ml-auto` / `mr-auto` |
| `text-center/start/end` | `text-center/left/right` |
| `text-muted` | `text-muted-foreground` |
| `text-primary/danger/success/warning` | `text-primary` / `text-destructive` / `text-success` / `text-warning` (tokens) |
| `fw-bold` / `fw-semibold` / `fst-italic` | `font-bold` / `font-semibold` / `italic` |
| `fs-1..6`, `h1..h6` (classe) | `text-4xl..text-base` |
| `small` | `text-sm` |
| `w-100` / `h-100` | `w-full` / `h-full` |
| `rounded` / `rounded-circle` / `shadow` / `shadow-sm` | `rounded-md` / `rounded-full` / `shadow-md` / `shadow-sm` |
| `border` / `border-0` | `border` / `border-0` |
| `img-fluid` | `max-w-full h-auto` |
| `list-unstyled` | `list-none p-0` |
| `position-relative/absolute` | `relative/absolute` |
| `visually-hidden` | `sr-only` |
| `btn btn-primary` (em `<a>`/`<button>`) | `ui/button` ou `buttonVariants({ variant })` |
| `form-control` | `ui/input` |
| `table table-striped` | `ui/table` |

## Regras

- Nenhum import de `react-bootstrap`, `bootstrap`, `@mui/*`, `@emotion/*`.
- Nenhuma classe Bootstrap remanescente (`row`, `col-*`, `btn`, `form-control`, `d-flex`, `mb-3`...).
- Cores só via tokens (`bg-primary`, `text-foreground`...), não valores soltos.
- Textos continuam passando pelo `t()` do i18next.
