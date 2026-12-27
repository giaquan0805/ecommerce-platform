import type { FormEvent } from "react";
import { Container, Card, Form, Button, Alert } from "react-bootstrap";
import { Link, useNavigate } from "react-router";
import { useMutation } from "@tanstack/react-query";

import { register } from "../api/authApi";
import { getApiError } from "../../../shared/utils/getApiError";

import "../../../styles/auth.css";

export const RegisterPage = () => {
	const navigate = useNavigate();

	const registerMutation = useMutation({
		mutationFn: register,
		onSuccess: () => {
			navigate("/login", {
				replace: true,
				state: { registered: true },
			});
		},
	});

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		const formData = new FormData(event.currentTarget);

		registerMutation.mutate({
			fullName: String(formData.get("fullName") ?? ""),
			userName: String(formData.get("userName") ?? ""),
			email: String(formData.get("email") ?? ""),
			password: String(formData.get("password") ?? ""),
			confirmPassword: String(formData.get("confirmPassword") ?? ""),
		});
	};

	return (
		<Container className="auth-page">
			<Card className="auth-card">
				<Card.Body>
					<h3 className="auth-title">Đăng ký tài khoản</h3>

					{registerMutation.isError && (
						<Alert variant="danger" className="auth-error">
							{getApiError(registerMutation.error)}
						</Alert>
					)}

					<Form onSubmit={handleSubmit}>
						<Form.Group className="mb-3">
							<Form.Label>Họ và tên</Form.Label>

							<Form.Control
								name="fullName"
								placeholder="Nhập họ và tên"
								maxLength={100}
								autoComplete="name"
								required
							/>
						</Form.Group>

						<Form.Group className="mb-3">
							<Form.Label>Tên đăng nhập</Form.Label>

							<Form.Control
								name="userName"
								placeholder="Nhập tên đăng nhập"
								minLength={3}
								maxLength={50}
								pattern="[a-zA-Z0-9_]+"
								autoComplete="username"
								required
							/>
						</Form.Group>

						<Form.Group className="mb-3">
							<Form.Label>Email</Form.Label>

							<Form.Control
								name="email"
								type="email"
								placeholder="Nhập email"
								autoComplete="email"
								maxLength={256}
								required
							/>
						</Form.Group>

						<Form.Group className="mb-3">
							<Form.Label>Mật khẩu</Form.Label>

							<Form.Control
								name="password"
								type="password"
								placeholder="Nhập mật khẩu"
								minLength={8}
								maxLength={128}
								autoComplete="new-password"
								required
							/>
						</Form.Group>

						<Form.Group className="mb-4">
							<Form.Label>Xác nhận mật khẩu</Form.Label>

							<Form.Control
								name="confirmPassword"
								type="password"
								placeholder="Nhập lại mật khẩu"
								autoComplete="new-password"
								required
							/>
						</Form.Group>

						<Button
							type="submit"
							className="auth-submit w-100"
							disabled={registerMutation.isPending}
						>
							{registerMutation.isPending ? "Đang đăng ký..." : "Đăng ký"}
						</Button>
					</Form>

					<div className="text-center mt-4">
						Bạn đã có tài khoản? <Link to="/login">Đăng nhập</Link>
					</div>
				</Card.Body>
			</Card>
		</Container>
	);
};
