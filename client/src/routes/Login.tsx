import { useMutation } from '@tanstack/react-query';
import { BookOpen } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { zodResolver } from '@hookform/resolvers/zod';
import { endpoints } from '../api/queries';
import { setAuth } from '../api/client';

const schema = z.object({
  email: z.string().email(),
  password: z.string().min(10)
});

type FormValues = z.infer<typeof schema>;

export default function Login() {
  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: 'demo@netnotion.local', password: 'Password123!' }
  });
  const login = useMutation({
    mutationFn: endpoints.login,
    onSuccess: (auth) => {
      setAuth(auth);
      window.location.href = '/';
    }
  });

  return (
    <main className="login-screen">
      <section className="login-panel">
        <div className="brand-lockup">
          <BookOpen size={28} />
          <h1>NetNotion</h1>
        </div>
        <form onSubmit={form.handleSubmit((values) => login.mutate(values))}>
          <label>
            Email
            <input {...form.register('email')} />
            {form.formState.errors.email && <span>{form.formState.errors.email.message}</span>}
          </label>
          <label>
            Password
            <input type="password" {...form.register('password')} />
            {form.formState.errors.password && <span>{form.formState.errors.password.message}</span>}
          </label>
          {login.error && <p className="error-text">{login.error.message}</p>}
          <button type="submit" disabled={login.isPending}>{login.isPending ? 'Signing in...' : 'Sign in'}</button>
        </form>
      </section>
    </main>
  );
}
