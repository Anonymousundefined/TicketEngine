import { Link } from 'react-router-dom';
import { ArrowLeft, Mail, Phone, MapPin } from 'lucide-react';

function LegalLayout({ title, updated, children }) {
  return (
    <div className="min-h-[calc(100vh-8rem)] bg-slate-950 text-slate-200 py-10 px-4 sm:px-6">
      <div className="max-w-3xl mx-auto bg-slate-900/80 border border-slate-800 rounded-2xl p-6 sm:p-8">
        <Link
          to="/events"
          className="inline-flex items-center gap-2 text-xs text-slate-400 hover:text-white mb-6"
        >
          <ArrowLeft className="w-4 h-4" />
          <span>Back to Events</span>
        </Link>
        <h1 className="text-2xl sm:text-3xl font-bold text-white">{title}</h1>
        <p className="text-xs text-slate-400 mt-1 mb-6">Last updated: {updated}</p>
        <div className="space-y-4 text-sm leading-relaxed text-slate-300">{children}</div>
      </div>
    </div>
  );
}

export function TermsPage() {
  return (
    <LegalLayout title="Terms & Conditions" updated="December 2026">
      <p>
        Welcome to TicketEngine. By accessing or purchasing event tickets through our platform, you agree to
        these Terms &amp; Conditions.
      </p>
      <p>
        <strong>Seat Holds &amp; Checkout:</strong> Selecting a seat places a temporary 5-minute reservation lock.
        A booking is confirmed only after successful payment authorization via Razorpay.
      </p>
      <p>
        <strong>Ticket Validity:</strong> Each confirmed ticket admits one person to the specified event, date,
        and seat number shown in My Tickets.
      </p>
    </LegalLayout>
  );
}

export function PrivacyPage() {
  return (
    <LegalLayout title="Privacy Policy" updated="December 2026">
      <p>
        TicketEngine collects your name, verified email address, and mobile number solely to create your
        account, deliver booking confirmations, and verify ticket ownership at the venue.
      </p>
      <p>
        <strong>Payment Security:</strong> All card, UPI, and NetBanking transactions are processed securely by
        Razorpay. TicketEngine never stores your card number, CVV, or UPI PIN on its servers.
      </p>
    </LegalLayout>
  );
}

export function RefundPolicyPage() {
  return (
    <LegalLayout title="Refund & Cancellation Policy" updated="December 2026">
      <p>
        <strong>Event Cancellation:</strong> If an event is cancelled or rescheduled by the organizer, 100% of
        the ticket price will be refunded to your original payment method within 5–7 business days.
      </p>
      <p>
        <strong>Customer Cancellations:</strong> Cancellations requested at least 24 hours prior to the event
        start time are eligible for a full refund. No refunds are issued within 24 hours of the event.
      </p>
    </LegalLayout>
  );
}

export function ContactPage() {
  return (
    <LegalLayout title="Contact Us" updated="December 2026">
      <p>For booking assistance, payment queries, or refund requests, reach out to our support team:</p>
      <div className="bg-slate-950 border border-slate-800 rounded-xl p-4 space-y-3 text-sm">
        <div className="flex items-center gap-2.5">
          <Mail className="w-4 h-4 text-indigo-400" />
          <span>sgsadar441@gmail.com</span>
        </div>
        <div className="flex items-center gap-2.5">
          <Phone className="w-4 h-4 text-indigo-400" />
          <span>+91 7071247233</span>
        </div>
        <div className="flex items-center gap-2.5">
          <MapPin className="w-4 h-4 text-indigo-400" />
          <span>Lucknow, Uttar Pradesh, India</span>
        </div>
      </div>
    </LegalLayout>
  );
}
