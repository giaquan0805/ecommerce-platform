import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { isAxiosError } from "axios";

import { userProfileApi } from "../api/userProfileApi";
import { useAuth } from "../../auth/context/AuthContext";
import type { components } from "../../../shared/api/schema";

type UserProfile = components["schemas"]["UserProfileResponse"];

const getErrorMessage = (error: unknown): string => {
	if (isAxiosError(error)) {
		const message =
			error.response?.data?.detail || error.response?.data?.message;

		if (typeof message === "string") return message;
	}

	return "Thao tác thất bại. Vui lòng thử lại.";
};

// ==================== AVATAR ====================

const AvatarSection = ({ profile }: { profile: UserProfile }) => {
	const queryClient = useQueryClient();

	const [file, setFile] = useState<File | null>(null);
	const [message, setMessage] = useState("");
	const [error, setError] = useState("");

	const avatarMutation = useMutation({
		mutationFn: async (selectedFile: File | null) => {
			if (selectedFile) {
				await userProfileApi.uploadAvatar(selectedFile);
			} else {
				await userProfileApi.deleteAvatar();
			}
		},

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["user-profile"],
			});

			setFile(null);
			setMessage("Cập nhật ảnh đại diện thành công.");
			setError("");
		},

		onError: (error) => {
			setError(getErrorMessage(error));
		},
	});

	const handleFileChange = (selectedFile?: File) => {
		setFile(null);
		setError("");
		setMessage("");

		if (!selectedFile) return;

		if (
			!["image/jpeg", "image/png", "image/webp"].includes(selectedFile.type)
		) {
			setError("Chỉ chấp nhận ảnh JPG, PNG hoặc WebP.");
			return;
		}

		if (selectedFile.size > 2 * 1024 * 1024) {
			setError("Ảnh đại diện không được vượt quá 2 MB.");
			return;
		}

		setFile(selectedFile);
	};

	return (
		<div className="text-center border-start ps-md-4">
			{profile.avatarUrl ? (
				<img
					src={profile.avatarUrl}
					alt="Ảnh đại diện"
					width={120}
					height={120}
					className="rounded-circle object-fit-cover border mb-3"
				/>
			) : (
				<div
					className="rounded-circle bg-light d-flex align-items-center justify-content-center mx-auto mb-3"
					style={{ width: 120, height: 120 }}
				>
					<i className="bi bi-person text-secondary" style={{ fontSize: 65 }} />
				</div>
			)}

			<div>
				<label className="btn btn-outline-secondary mb-2">
					Chọn ảnh
					<input
						type="file"
						accept="image/jpeg,image/png,image/webp"
						hidden
						disabled={avatarMutation.isPending}
						onChange={(e) => {
							handleFileChange(e.target.files?.[0]);
							e.target.value = "";
						}}
					/>
				</label>
			</div>

			{file && (
				<div className="mb-2">
					<small className="d-block text-break mb-2">{file.name}</small>

					<button
						className="btn btn-sm account-primary-btn"
						disabled={avatarMutation.isPending}
						onClick={() => {
							setError("");
							setMessage("");
							avatarMutation.mutate(file);
						}}
					>
						Lưu ảnh
					</button>
				</div>
			)}

			{profile.avatarUrl && (
				<button
					className="btn btn-sm btn-outline-danger"
					disabled={avatarMutation.isPending}
					onClick={() => {
						if (window.confirm("Bạn có muốn xóa ảnh đại diện?")) {
							setMessage("");
							setError("");
							avatarMutation.mutate(null);
						}
					}}
				>
					Xóa ảnh
				</button>
			)}

			<div className="text-muted small mt-3">Dung lượng tối đa: 2 MB</div>

			<div className="text-muted small">Định dạng: JPG, PNG, WebP</div>

			{avatarMutation.isPending && <p className="small mt-2">Đang xử lý...</p>}

			{message && <p className="text-success small mt-2">{message}</p>}

			{error && <p className="text-danger small mt-2">{error}</p>}
		</div>
	);
};

// ==================== PROFILE FORM ====================

const ProfileForm = ({ profile }: { profile: UserProfile }) => {
	const queryClient = useQueryClient();

	const [fullName, setFullName] = useState(profile.fullName ?? "");

	const [phoneNumber, setPhoneNumber] = useState(profile.phoneNumber ?? "");

	const updateMutation = useMutation({
		mutationFn: userProfileApi.updateProfile,

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["user-profile"],
			});
		},
	});

	return (
		<form
			onSubmit={(e) => {
				e.preventDefault();

				if (!fullName.trim() || updateMutation.isPending) return;

				updateMutation.mutate({
					fullName: fullName.trim(),
					phoneNumber: phoneNumber.trim() || null,
				});
			}}
		>
			<div className="mb-3">
				<label className="form-label">Tên đăng nhập</label>

				<input
					className="form-control"
					value={profile.userName ?? ""}
					disabled
				/>
			</div>

			<div className="mb-3">
				<label className="form-label">Họ và tên *</label>

				<input
					className="form-control"
					maxLength={100}
					required
					value={fullName}
					onChange={(e) => setFullName(e.target.value)}
				/>
			</div>

			<div className="mb-3">
				<label className="form-label">Email</label>

				<input className="form-control" value={profile.email ?? ""} disabled />
			</div>

			<div className="mb-3">
				<label className="form-label">Số điện thoại</label>

				<input
					type="tel"
					className="form-control"
					maxLength={20}
					value={phoneNumber}
					onChange={(e) => setPhoneNumber(e.target.value)}
				/>
			</div>

			{updateMutation.isError && (
				<div className="alert alert-danger">
					{getErrorMessage(updateMutation.error)}
				</div>
			)}

			{updateMutation.isSuccess && (
				<div className="alert alert-success">
					Cập nhật thông tin thành công.
				</div>
			)}

			<button
				type="submit"
				className="btn account-primary-btn px-4"
				disabled={!fullName.trim() || updateMutation.isPending}
			>
				{updateMutation.isPending ? "Đang lưu..." : "Lưu thông tin"}
			</button>
		</form>
	);
};

// ==================== CHANGE PASSWORD ====================

const ChangePasswordForm = () => {
	const navigate = useNavigate();
	const { logoutUser } = useAuth();

	const [currentPassword, setCurrentPassword] = useState("");
	const [newPassword, setNewPassword] = useState("");
	const [confirmPassword, setConfirmPassword] = useState("");
	const [error, setError] = useState("");

	const passwordMutation = useMutation({
		mutationFn: userProfileApi.changePassword,

		onSuccess: () => {
			window.alert("Đổi mật khẩu thành công. Vui lòng đăng nhập lại.");

			logoutUser();

			navigate("/login", { replace: true });
		},

		onError: (error) => {
			setError(getErrorMessage(error));
		},
	});

	const handleSubmit = (e: React.FormEvent<HTMLFormElement>) => {
		e.preventDefault();

		if (passwordMutation.isPending) return;

		setError("");

		if (newPassword.length < 8) {
			setError("Mật khẩu mới phải có ít nhất 8 ký tự.");
			return;
		}

		if (currentPassword === newPassword) {
			setError("Mật khẩu mới phải khác mật khẩu hiện tại.");
			return;
		}

		if (newPassword !== confirmPassword) {
			setError("Mật khẩu xác nhận không khớp.");
			return;
		}

		passwordMutation.mutate({
			currentPassword,
			newPassword,
			confirmPassword,
		});
	};

	return (
		<div className="bg-white rounded p-4 mt-3">
			<h5>Đổi mật khẩu</h5>

			<hr />

			<form onSubmit={handleSubmit} style={{ maxWidth: 550 }}>
				<div className="mb-3">
					<label className="form-label">Mật khẩu hiện tại</label>

					<input
						type="password"
						className="form-control"
						autoComplete="current-password"
						required
						maxLength={128}
						value={currentPassword}
						onChange={(e) => setCurrentPassword(e.target.value)}
					/>
				</div>

				<div className="mb-3">
					<label className="form-label">Mật khẩu mới</label>

					<input
						type="password"
						className="form-control"
						autoComplete="new-password"
						required
						minLength={8}
						maxLength={128}
						value={newPassword}
						onChange={(e) => setNewPassword(e.target.value)}
					/>

					<small className="text-muted">
						Tối thiểu 8 ký tự, gồm chữ hoa, chữ thường, chữ số và ký tự đặc
						biệt.
					</small>
				</div>

				<div className="mb-3">
					<label className="form-label">Xác nhận mật khẩu mới</label>

					<input
						type="password"
						className="form-control"
						autoComplete="new-password"
						required
						maxLength={128}
						value={confirmPassword}
						onChange={(e) => setConfirmPassword(e.target.value)}
					/>
				</div>

				{error && <div className="alert alert-danger">{error}</div>}

				<button
					type="submit"
					className="btn account-primary-btn px-4"
					disabled={passwordMutation.isPending}
				>
					{passwordMutation.isPending ? "Đang xử lý..." : "Đổi mật khẩu"}
				</button>
			</form>
		</div>
	);
};

// ==================== PROFILE PAGE ====================

export const ProfilePage = () => {
	const { user } = useAuth();

	const profileQuery = useQuery({
		queryKey: ["user-profile", user?.userId],
		queryFn: userProfileApi.getProfile,
		enabled: !!user?.userId,
	});

	if (profileQuery.isPending) {
		return <div className="p-4">Đang tải hồ sơ...</div>;
	}

	if (profileQuery.isError || !profileQuery.data) {
		return (
			<div className="alert alert-danger">Không thể tải thông tin cá nhân.</div>
		);
	}

	const profile = profileQuery.data;

	return (
		<>
			<div className="bg-white rounded p-4">
				<h5>Hồ sơ của tôi</h5>

				<p className="text-muted">
					Quản lý thông tin hồ sơ để bảo mật tài khoản.
				</p>

				<hr />

				<div className="row g-4 py-3">
					<div className="col-md-8">
						<ProfileForm key={profile.userId} profile={profile} />
					</div>

					<div className="col-md-4">
						<AvatarSection profile={profile} />
					</div>
				</div>
			</div>

			<ChangePasswordForm />
		</>
	);
};
