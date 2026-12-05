import { Link } from 'react-router-dom';

export function Footer() {
  return (
    <footer className="border-t border-slate-800/80 bg-slate-950 text-slate-400 text-xs py-6 px-4 sm:px-6 mt-auto">
      <div className="max-w-5xl mx-auto flex flex-col sm:flex-row items-center justify-between gap-4">
        <p>© {new Date().getFullYear()} TicketEngine. All rights reserved.</p>
        <div className="flex flex-wrap items-center justify-center gap-5">
          <Link to="/terms" className="hover:text-white transition">Terms &amp; Conditions</Link>
          <Link to="/privacy" className="hover:text-white transition">Privacy Policy</Link>
          <Link to="/refund-policy" className="hover:text-white transition">Refund Policy</Link>
          <Link to="/contact" className="hover:text-white transition">Contact Us</Link>
        </div>
      </div>
    </footer>
  );
}
