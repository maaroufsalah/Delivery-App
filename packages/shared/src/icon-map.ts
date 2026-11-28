/**
 * JEU D'ICÔNES — chantier « Identité Wimo », point 2 (Paramètres > Apparence > Jeu d'icônes).
 *
 * La table UNIQUE icône logique → icône du jeu « Wimo ». L'icône logique est le nom d'affichage de l'icône Lucide
 * (`Package`, `TriangleAlert`…) que les écrans utilisent déjà : « Classique » la rend telle quelle (Lucide), « Wimo »
 * la remplace par son équivalent Phosphor (style distinct, trait arrondi, bicolore). Une icône absente de la table
 * reste en Lucide. Le web et le mobile lisent la même table. Jamais d'icône de cochon ni de tirelire.
 */
export const ICON_SETS = ['classic', 'wimo'] as const;
export type IconSet = (typeof ICON_SETS)[number];

export const WIMO_ICONS: Readonly<Record<string, string>> = {
  // Menu et coques
  LayoutDashboard: 'SquaresFour',
  House: 'House',
  Package: 'Package',
  PackagePlus: 'Package',
  PackageCheck: 'SealCheck',
  PackageX: 'Prohibit',
  PackageSearch: 'MagnifyingGlass',
  Truck: 'Truck',
  ClipboardList: 'ClipboardText',
  ClipboardCheck: 'ListChecks',
  Route: 'Path',
  RotateCcw: 'ArrowCounterClockwise',
  Undo2: 'ArrowUUpLeft',
  FileText: 'FileText',
  FileSignature: 'Signature',
  FileSpreadsheet: 'FileXls',
  CreditCard: 'CreditCard',
  Banknote: 'Money',
  ReceiptText: 'Receipt',
  Receipt: 'Receipt',
  HandCoins: 'HandCoins',
  Landmark: 'Bank',
  Wallet: 'Wallet',
  Coins: 'Coins',
  Boxes: 'Cube',
  Layers: 'Stack',
  Warehouse: 'Warehouse',
  ShoppingCart: 'ShoppingCart',
  Store: 'Storefront',
  Bike: 'Bicycle',
  Users: 'Users',
  User: 'User',
  UserRound: 'UserCircle',
  UserCog: 'UserGear',
  ShieldCheck: 'ShieldCheck',
  Building2: 'Buildings',
  MessageSquare: 'ChatCircleText',
  MessageSquareWarning: 'ChatCircleDots',
  Inbox: 'Tray',
  Map: 'MapTrifold',
  MapPin: 'MapPin',
  MapPinned: 'MapPinLine',
  MapPinX: 'MapPinLine',
  Signpost: 'Signpost',
  Tags: 'Tag',
  Megaphone: 'Megaphone',
  Newspaper: 'Newspaper',
  Backpack: 'Backpack',
  Settings: 'Gear',
  // Paramètres
  SlidersHorizontal: 'Sliders',
  Paintbrush: 'PaintBrush',
  Palette: 'Palette',
  PlugZap: 'Plug',
  History: 'ClockCounterClockwise',
  KeyRound: 'Key',
  ToggleLeft: 'ToggleLeft',
  Handshake: 'Handshake',
  Languages: 'Translate',
  // En-tête et actions
  Bell: 'Bell',
  LogOut: 'SignOut',
  Menu: 'List',
  Moon: 'Moon',
  Sun: 'Sun',
  Plus: 'Plus',
  Upload: 'UploadSimple',
  Download: 'DownloadSimple',
  Printer: 'Printer',
  Eye: 'Eye',
  Lock: 'Lock',
  PanelLeftClose: 'SidebarSimple',
  PanelLeftOpen: 'SidebarSimple',
  // Tableaux de bord
  Gauge: 'Gauge',
  TrendingUp: 'TrendUp',
  TrendingDown: 'TrendDown',
  Trophy: 'Trophy',
  Medal: 'Medal',
  Timer: 'Timer',
  Clock: 'Clock',
  TriangleAlert: 'Warning',
  CircleAlert: 'WarningCircle',
  CircleCheck: 'CheckCircle',
  CircleX: 'XCircle',
  Scale: 'Scales',
  Percent: 'Percent',
  PhoneCall: 'Phone',
  CalendarRange: 'CalendarBlank',
  Crown: 'Crown',
  Star: 'Star',
  ListChecks: 'ListChecks',
  Ban: 'Prohibit',
  ScanLine: 'Barcode',
};

/** Le nom de l'icône Wimo d'une icône logique, ou `null` (l'icône reste en Lucide). */
export function wimoIconOf(name: string | undefined | null): string | null {
  return name ? (WIMO_ICONS[name] ?? null) : null;
}
