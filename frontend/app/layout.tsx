import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "NERQIA | Estado técnico",
  description: "Validación técnica de la arquitectura base de NERQIA",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="es">
      <body>{children}</body>
    </html>
  );
}
