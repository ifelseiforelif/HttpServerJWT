const API = "http://localhost:5000";

const btnLogin = document.getElementById("btn-login");
btnLogin.addEventListener("click", () => {
  login();
});
const btnProfile = document.getElementById("btn-profile");
btnProfile.addEventListener("click", () => {
  getProfile();
});

async function login() {
  const email = document.getElementById("email").value;
  const password = document.getElementById("password").value;
  console.log(email, password);
  const response = await fetch(API + "/login", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify({ email, password }),
  });
  if (response.status === 200) {
    const data = await response.json();
    localStorage.setItem("token", data.token);
    document.getElementById("loginResult").textContent =
      "Logged in! Token saved to localStorage";
  } else {
    document.getElementById("loginResult").textContent = "Login failed!";
  }
}

async function getProfile() {
  const token = localStorage.getItem("token");

  if (!token) {
    document.getElementById("profileResult").textContent =
      "You must login first!";
    return;
  }

  const response = await fetch(API + "/profile", {
    method: "GET",
    headers: {
      Authorization: "Bearer " + token,
    },
  });

  if (response.status === 200) {
    const text = await response.text();
    document.getElementById("profileResult").textContent = text;
  } else {
    document.getElementById("profileResult").textContent = "Unauthorized!";
  }
}
