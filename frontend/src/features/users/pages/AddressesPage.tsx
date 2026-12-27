import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { userAddressApi } from "../api/userAddressApi";
import { useAuth } from "../../auth/context/AuthContext";
import type { components } from "../../../shared/api/schema";

type UserAddress = components["schemas"]["UserAddressResponse"];

interface AddressForm {
	receiverName: string;
	receiverPhone: string;
	province: string;
	ward: string;
	addressLine: string;
	isDefault: boolean;
}

const initialForm: AddressForm = {
	receiverName: "",
	receiverPhone: "",
	province: "",
	ward: "",
	addressLine: "",
	isDefault: false,
};

const getErrorMessage = (error: unknown): string => {
	if (isAxiosError(error)) {
		const message =
			error.response?.data?.detail || error.response?.data?.message;

		if (typeof message === "string") return message;
	}

	return "Thao tác thất bại. Vui lòng thử lại.";
};

export const AddressesPage = () => {
	const queryClient = useQueryClient();
	const { user } = useAuth();

	const [showModal, setShowModal] = useState(false);
	const [editingAddress, setEditingAddress] = useState<UserAddress | null>(
		null,
	);

	const [form, setForm] = useState<AddressForm>(initialForm);

	const addressesQuery = useQuery({
		queryKey: ["user-addresses", user?.userId],
		queryFn: userAddressApi.getAddresses,
		enabled: !!user?.userId,
	});

	const refreshAddresses = () => {
		return queryClient.invalidateQueries({
			queryKey: ["user-addresses", user?.userId],
		});
	};

	const saveMutation = useMutation({
		mutationFn: async () => {
			const request = {
				receiverName: form.receiverName.trim(),
				receiverPhone: form.receiverPhone.trim(),
				province: form.province.trim(),
				ward: form.ward.trim(),
				addressLine: form.addressLine.trim(),
			};

			if (editingAddress) {
				return userAddressApi.updateAddress(String(editingAddress.id), request);
			}

			return userAddressApi.createAddress({
				...request,
				isDefault: form.isDefault,
			});
		},

		onSuccess: async () => {
			await refreshAddresses();
			setShowModal(false);
		},
	});

	const actionMutation = useMutation({
		mutationFn: async ({
			id,
			action,
		}: {
			id: string;
			action: "delete" | "default";
		}) => {
			if (action === "delete") {
				await userAddressApi.deleteAddress(id);
			} else {
				await userAddressApi.setDefaultAddress(id);
			}
		},

		onSuccess: refreshAddresses,
	});

	const addresses = addressesQuery.data ?? [];

	const isBusy = saveMutation.isPending || actionMutation.isPending;

	const openModal = (address?: UserAddress) => {
		saveMutation.reset();

		setEditingAddress(address ?? null);

		if (address) {
			setForm({
				receiverName: address.receiverName ?? "",
				receiverPhone: address.receiverPhone ?? "",
				province: address.province ?? "",
				ward: address.ward ?? "",
				addressLine: address.addressLine ?? "",
				isDefault: address.isDefault ?? false,
			});
		} else {
			setForm({
				...initialForm,
				isDefault: addresses.length === 0,
			});
		}

		setShowModal(true);
	};

	const handleDelete = (id: string) => {
		if (window.confirm("Bạn có muốn xóa địa chỉ này?")) {
			actionMutation.mutate({
				id,
				action: "delete",
			});
		}
	};

	const isValid =
		!!form.receiverName.trim() &&
		/^0[0-9]{9}$/.test(form.receiverPhone.trim()) &&
		!!form.province.trim() &&
		!!form.ward.trim() &&
		!!form.addressLine.trim();

	return (
		<div className="bg-white rounded p-4">
			<div className="d-flex justify-content-between align-items-center mb-3">
				<h5 className="mb-0">Địa chỉ của tôi</h5>

				<button
					className="btn account-primary-btn"
					disabled={
						addressesQuery.isPending ||
						addressesQuery.isError ||
						addresses.length >= 10 ||
						isBusy
					}
					onClick={() => openModal()}
				>
					<i className="bi bi-plus-lg me-2" />
					Thêm địa chỉ mới
				</button>
			</div>

			<hr />

			{actionMutation.isError && (
				<div className="alert alert-danger">
					{getErrorMessage(actionMutation.error)}
				</div>
			)}

			{addressesQuery.isPending ? (
				<p>Đang tải địa chỉ...</p>
			) : addressesQuery.isError ? (
				<p className="text-danger">Không thể tải danh sách địa chỉ.</p>
			) : (
				<>
					{addresses.map((address) => (
						<div key={address.id} className="border-bottom py-3">
							<div className="row g-3">
								<div className="col-md-8">
									<div className="d-flex align-items-center gap-3 flex-wrap mb-2">
										<strong>{address.receiverName}</strong>

										<span className="text-muted">{address.receiverPhone}</span>
									</div>

									<div className="text-secondary">{address.addressLine}</div>

									<div className="text-secondary">
										{address.ward}, {address.province}
									</div>

									{address.isDefault && (
										<span className="address-default-badge mt-2">Mặc định</span>
									)}
								</div>

								<div className="col-md-4 text-md-end">
									<div className="d-flex justify-content-md-end gap-3 mb-2">
										<button
											className="btn btn-link address-update-btn p-0 text-decoration-none"
											disabled={isBusy}
											onClick={() => openModal(address)}
										>
											Cập nhật
										</button>

										<button
											className="btn btn-link text-danger p-0 text-decoration-none"
											disabled={isBusy}
											onClick={() => handleDelete(String(address.id))}
										>
											Xóa
										</button>
									</div>

									{!address.isDefault && (
										<button
											className="btn btn-sm account-outline-btn"
											disabled={isBusy}
											onClick={() =>
												actionMutation.mutate({
													id: String(address.id),
													action: "default",
												})
											}
										>
											Thiết lập mặc định
										</button>
									)}
								</div>
							</div>
						</div>
					))}

					{!addresses.length && (
						<div className="text-center py-5">
							<i
								className="bi bi-geo-alt text-muted"
								style={{ fontSize: 55 }}
							/>

							<p className="text-muted mt-3">Bạn chưa có địa chỉ nhận hàng.</p>
						</div>
					)}

					<small className="text-muted d-block mt-3">
						{addresses.length}/10 địa chỉ
					</small>
				</>
			)}

			{/* Modal thêm / sửa địa chỉ */}
			<Modal
				className="account-address-modal"
				show={showModal}
				onHide={() => {
					if (!saveMutation.isPending) {
						setShowModal(false);
					}
				}}
				centered
			>
				<form
					onSubmit={(e) => {
						e.preventDefault();

						if (isValid && !isBusy) {
							saveMutation.mutate();
						}
					}}
				>
					<Modal.Header closeButton={!saveMutation.isPending}>
						<Modal.Title>
							{editingAddress ? "Cập nhật địa chỉ" : "Địa chỉ mới"}
						</Modal.Title>
					</Modal.Header>

					<Modal.Body>
						<div className="row g-3">
							<div className="col-md-6">
								<label className="form-label">Họ và tên *</label>

								<input
									className="form-control"
									value={form.receiverName}
									maxLength={150}
									required
									onChange={(e) =>
										setForm((prev) => ({
											...prev,
											receiverName: e.target.value,
										}))
									}
								/>
							</div>

							<div className="col-md-6">
								<label className="form-label">Số điện thoại *</label>

								<input
									type="tel"
									className="form-control"
									value={form.receiverPhone}
									maxLength={10}
									pattern="0[0-9]{9}"
									required
									onChange={(e) =>
										setForm((prev) => ({
											...prev,
											receiverPhone: e.target.value,
										}))
									}
								/>
							</div>

							<div className="col-12">
								<label className="form-label">Tỉnh / Thành phố *</label>

								<input
									className="form-control"
									value={form.province}
									maxLength={100}
									required
									placeholder="Ví dụ: TP. Hồ Chí Minh"
									onChange={(e) =>
										setForm((prev) => ({
											...prev,
											province: e.target.value,
										}))
									}
								/>
							</div>

							<div className="col-12">
								<label className="form-label">Phường / Xã *</label>

								<input
									className="form-control"
									value={form.ward}
									maxLength={100}
									required
									onChange={(e) =>
										setForm((prev) => ({
											...prev,
											ward: e.target.value,
										}))
									}
								/>
							</div>

							<div className="col-12">
								<label className="form-label">Địa chỉ cụ thể *</label>

								<textarea
									className="form-control"
									rows={3}
									value={form.addressLine}
									maxLength={255}
									required
									placeholder="Số nhà, tên đường..."
									onChange={(e) =>
										setForm((prev) => ({
											...prev,
											addressLine: e.target.value,
										}))
									}
								/>
							</div>

							{!editingAddress && (
								<div className="col-12">
									<div className="form-check">
										<input
											id="defaultAddress"
											type="checkbox"
											className="form-check-input"
											checked={form.isDefault}
											disabled={addresses.length === 0}
											onChange={(e) =>
												setForm((prev) => ({
													...prev,
													isDefault: e.target.checked,
												}))
											}
										/>

										<label
											htmlFor="defaultAddress"
											className="form-check-label"
										>
											Đặt làm địa chỉ mặc định
										</label>
									</div>
								</div>
							)}
						</div>

						{saveMutation.isError && (
							<div className="alert alert-danger mt-3">
								{getErrorMessage(saveMutation.error)}
							</div>
						)}
					</Modal.Body>

					<Modal.Footer>
						<Button
							variant="secondary"
							disabled={saveMutation.isPending}
							onClick={() => setShowModal(false)}
						>
							Hủy
						</Button>

						<button
							className="btn account-primary-btn"
							style={{ backgroundColor: "#e85d26" }}
							disabled={!isValid || isBusy}
						>
							{saveMutation.isPending ? "Đang lưu..." : "Hoàn thành"}
						</button>
					</Modal.Footer>
				</form>
			</Modal>
		</div>
	);
};
