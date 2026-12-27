import { useState, type FormEvent } from "react";
import { Container, Card, Form, Button, Alert } from "react-bootstrap";
import { Link, useNavigate, useLocation } from "react-router";
import { useMutation } from "@tanstack/react-query";

import { login } from "../api/authApi";
import { useAuth } from "../context/AuthContext";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/auth.css";
import { FiEye, FiEyeOff } from "react-icons/fi";

export const LoginPage = () => {
	const navigate = useNavigate();
	const location = useLocation();
	const { loginUser } = useAuth();
	const [showPassword, setShowPassword] = useState(false);

	const loginMutation = useMutation({
		mutationFn: login,

		onSuccess: (data) => {
			loginUser(data);

			const roles = data.roles ?? [];

			// Admin
			if (roles.includes("Admin")) {
				navigate("/admin", { replace: true });
				return;
			}

			// Seller
			if (roles.includes("Seller")) {
				navigate("/seller", { replace: true });
				return;
			}

			// Customer
			const from = location.state?.from;

			const destination =
				typeof from === "string" &&
				from.startsWith("/") &&
				!from.startsWith("//")
					? from
					: "/";

			navigate(destination, { replace: true });
		},
	});

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		const formData = new FormData(event.currentTarget);

		loginMutation.mutate({
			identifier: String(formData.get("identifier") ?? ""),
			password: String(formData.get("password") ?? ""),
		});
	};

	return (
		<Container className="auth-page">
			<Card className="auth-card">
				<Card.Body>
					<h3 className="auth-title">Đăng nhập</h3>

					{location.state?.registered && (
						<Alert variant="success">
							Đăng ký thành công. Vui lòng đăng nhập.
						</Alert>
					)}

					{loginMutation.isError && (
						<Alert variant="danger" className="auth-error">
							{getApiError(loginMutation.error)}
						</Alert>
					)}

					<Form onSubmit={handleSubmit}>
						<Form.Group className="mb-3">
							<Form.Label>Tên đăng nhập hoặc Email</Form.Label>

							<Form.Control
								name="identifier"
								type="text"
								placeholder="Nhập tên đăng nhập hoặc email"
								autoComplete="username"
								required
							/>
						</Form.Group>

						<Form.Group className="mb-4" controlId="login-password">
							<Form.Label>Mật khẩu</Form.Label>

							<div className="auth-password-field">
								<Form.Control
									name="password"
									type={showPassword ? "text" : "password"}
									placeholder="Nhập mật khẩu"
									autoComplete="current-password"
									required
								/>

								<button
									type="button"
									className="auth-password-toggle"
									aria-label={showPassword ? "Ẩn mật khẩu" : "Hiện mật khẩu"}
									onClick={() => setShowPassword((prev) => !prev)}
								>
									{showPassword ? <FiEyeOff size={18} /> : <FiEye size={18} />}
								</button>
							</div>
						</Form.Group>

						<Button
							type="submit"
							className="auth-submit w-100"
							disabled={loginMutation.isPending}
						>
							{loginMutation.isPending ? "Đang đăng nhập..." : "Đăng nhập"}
						</Button>
					</Form>

					<div className="text-center mt-4">
						Bạn chưa có tài khoản? <Link to="/register">Đăng ký</Link>
					</div>
				</Card.Body>
			</Card>
		</Container>
	);
};
