<script lang="ts">
  import { onDestroy } from 'svelte';
  import Router from 'svelte-spa-router';
  import Login from './routes/Login.svelte';
  import Register from './routes/Register.svelte';
  import AppLayout from './routes/AppLayout.svelte';
  import InvitePage from './routes/InvitePage.svelte';
  import { themeStore } from './lib/stores/themeStore';
  import VerifyEmail from './routes/VerifyEmail.svelte';
  import ForgotPassword from './routes/ForgotPassword.svelte';
  import ResetPassword from './routes/ResetPassword.svelte';
  import PrivacyPolicy from './routes/PrivacyPolicy.svelte';
  import Terms from './routes/Terms.svelte';

  const routes = {
    '/': Login,
    '/register': Register,
    '/app': AppLayout,
    '/invite/:token': InvitePage,
    '/verify-email': VerifyEmail,
    '/forgot-password': ForgotPassword,
    '/reset-password': ResetPassword,
    '/privacy': PrivacyPolicy,
    '/terms': Terms,
    '*': Login  // ismeretlen route: login
  };

  // HTML tag class frissítése témaváltáskor
  onDestroy(themeStore.subscribe(theme => {
    document.documentElement.classList.remove('dark', 'light');
    document.documentElement.classList.add(theme);
  }));
</script>

<Router {routes} />