/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./Pages/**/*.{cshtml,js}",
    "./Views/**/*.{cshtml,js}",
    "./wwwroot/**/*.{html,js}"
  ],
  theme: {
    extend: {
      colors: {
        primary: "#F237A1",
        secondary: "#2C40A7",
        surface: "#FFFDF7",
        text: "#111827",
        success: "#16A34A",
        warning: "#D97706",
        danger: "#DC2626"
      },
      fontFamily: {
        sans: ["Space Grotesk", "sans-serif"],
        display: ["Space Grotesk", "sans-serif"],
        mono: ["Overpass Mono", "monospace"]
      },
      spacing: {
        1: "4px",
        2: "8px",
        3: "12px",
        4: "16px",
        6: "24px",
        8: "32px"
      },
      fontSize: {
        xs: ["12px", { lineHeight: "16px" }],
        sm: ["14px", { lineHeight: "20px" }],
        base: ["16px", { lineHeight: "24px" }],
        lg: ["20px", { lineHeight: "28px" }],
        xl: ["24px", { lineHeight: "32px" }],
        "2xl": ["32px", { lineHeight: "40px" }]
      }
    }
  },
  plugins: []
};
