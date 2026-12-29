export function NewPasswordFields() {
  return (
    <>
      <label>
        Nova senha (mínimo de 10 caracteres)
        <input
          name="password"
          type="password"
          autoComplete="new-password"
          minLength={10}
          required
        />
      </label>
      <label>
        Repita a senha
        <input name="confirmation" type="password" autoComplete="new-password" required />
      </label>
    </>
  );
}
