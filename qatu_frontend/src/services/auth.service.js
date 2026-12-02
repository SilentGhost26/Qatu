import {
  createUserWithEmailAndPassword,
  signInWithEmailAndPassword,
  updateProfile,
  signOut,
  onIdTokenChanged,
} from "firebase/auth";

import { auth } from "./firebase.js";

let pendingAuthFlow = Promise.resolve();

/**
 * Serializes account operations and delays session reads until they finish.
 * @template T
 * @param {(...args: any[]) => Promise<T>} operation The account operation.
 * @param {...any} args Arguments passed to the operation.
 * @returns {Promise<T>} The operation result, preserving failures for the caller.
 */
export function runAuthFlow(operation, ...args) {
  const flow = pendingAuthFlow.then(operation.bind(null, ...args));
  pendingAuthFlow = settleAuthFlow(flow);
  return flow;
}

/**
 * Keeps later account operations and session reads running after a failed flow.
 * The caller receives the original rejection from runAuthFlow and handles it,
 * so this queue barrier does not log the same failure again.
 * @param {Promise<unknown>} flow The account operation tracked by the queue.
 * @returns {Promise<void>} Resolves after the operation settles, even if it fails.
 */
async function settleAuthFlow(flow) {
  try {
    await flow;
  } catch {}
}

export async function register(name, email, password) {
  const credential = await createUserWithEmailAndPassword(
    auth,
    email,
    password
  );

  await updateProfile(credential.user, { displayName: name });
  return credential.user;
}

export async function login(email, password) {
  const credential = await signInWithEmailAndPassword(
    auth,
    email,
    password
  );

  return credential.user;
}

export async function logout() {
  await signOut(auth);
}

export async function getIdToken() {
  await auth.authStateReady();

  const user = auth.currentUser;

  if (!user) {
    throw new Error("You must be logged in");
  }
  return user.getIdToken();
}

/**
 * Reads the user and role claims after Firebase restoration and pending account operations finish.
 * @returns {Promise<{user: import('firebase/auth').User | null, roles: string[]}>}
 * The current session, with no roles when signed out or no role claim is present.
 * @throws {Error} If Firebase cannot restore the session or retrieve the ID token.
 */
export async function getSession() {
  await auth.authStateReady();
  await pendingAuthFlow;

  const user = auth.currentUser;
  if (!user) return { user: null, roles: [] };

  const { claims } = await user.getIdTokenResult();
  const roleClaim = claims.role;
  const roles = Array.isArray(roleClaim)
    ? roleClaim.filter((role) => typeof role === "string")
    : typeof roleClaim === "string" ? [roleClaim] : [];

  return { user, roles };
}

/**
 * Observes sign-in, sign-out, and ID token refreshes, including updated role claims.
 * @param {(user: import('firebase/auth').User | null) => void} callback Session change listener.
 * @param {(error: Error) => void} [onError] Authentication observer error listener.
 * @returns {() => void} Stops observing session changes.
 */
export function observeAuthState(callback, onError) {
  return onIdTokenChanged(auth, callback, onError);
}

export async function isAdmin(){
  await auth.authStateReady();
  const user = auth.currentUser;

  if (!user){
    return false;

  }else{
    const { claims } = await user.getIdTokenResult(true);
    console.debug("[isAdmin] claims:", claims);

    return [].concat(claims.role ?? []).includes("Admin");
  }
}
