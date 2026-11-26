/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        // Paleta oficial Agile Talent 360
        night: {
          950: '#070A12', // Fondo sidebar principal
          900: '#0B0F1C', // Fondo sidebar cards / hover
          850: '#0F1527',
          800: '#151C33',
          700: '#1E2849',
        },
        brand: {
          violet: '#8B5CF6',
          violetDark: '#6D28D9',
          electric: '#3B82F6',
          electricDark: '#1D4ED8',
          cyan: '#06B6D4',
          accent: '#6366F1',
        },
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', '-apple-system', 'BlinkMacSystemFont', 'Segoe UI', 'Roboto', 'sans-serif'],
      },
      boxShadow: {
        'soft': '0 4px 20px -2px rgba(15, 23, 42, 0.05), 0 2px 6px -1px rgba(15, 23, 42, 0.03)',
        'soft-lg': '0 10px 25px -3px rgba(15, 23, 42, 0.07), 0 4px 10px -2px rgba(15, 23, 42, 0.04)',
        'glow-violet': '0 0 25px -5px rgba(139, 92, 246, 0.3)',
        'glow-electric': '0 0 25px -5px rgba(59, 130, 246, 0.3)',
      },
      backgroundImage: {
        'wave-gradient': 'linear-gradient(135deg, #0A0D1A 0%, #151833 40%, #1E1B4B 70%, #0F172A 100%)',
        'badge-gradient': 'linear-gradient(90deg, #6366F1 0%, #8B5CF6 50%, #3B82F6 100%)',
      }
    },
  },
  plugins: [],
}
