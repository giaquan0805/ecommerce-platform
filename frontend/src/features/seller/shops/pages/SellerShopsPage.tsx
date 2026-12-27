import { useState, type FormEvent } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { shopApi, type ShopOwnerResponse } from "../api/shopApi";
import { useMyShops } from "../hooks/useMyShops";
import { getShopStatus } from "../utils/shopStatus";
import { getApiError } from "../../../../shared/utils/getApiError";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";

export const SellerShopsPage = () => {
	const queryClient = useQueryClient();

	const { data: shops = [], isLoading, isError } = useMyShops();

	const [showForm, setShowForm] = useState(false);
	const [editingId, setEditingId] = useState<string | null>(null);

	const [name, setName] = useState("");
	const [description, setDescription] = useState("");
	const [shippingFee, setShippingFee] = useState("0");

	const [error, setError] = useState("");

	const resetForm = () => {
		setEditingId(null);
		setName("");
		setDescription("");
		setShippingFee("0");
		setError("");
		setShowForm(false);
	};

	const saveMutation = useMutation({
		mutationFn: async () => {
			const request = {
				name: name.trim(),
				description: description.trim() || null,
				defaultShippingFee: Number(shippingFee),
			};

			if (editingId) {
				return shopApi.updateShop(editingId, request);
			}

			return shopApi.createShop(request);
		},

		onSuccess: async () => {
			await queryClient.invalidateQueries({
				queryKey: ["my-shops"],
			});

			resetForm();
		},

		onError: (error) => {
			setError(getApiError(error));
		},
	});

	const actionMutation = useMutation({
		mutationFn: (action: () => Promise<unknown>) => action(),

		onSuccess: async () => {
			await queryClient.invalidateQueries({
				queryKey: ["my-shops"],
			});
		},

		onError: (error) => {
			setError(getApiError(error));
		},
	});

	const isBusy = saveMutation.isPending || actionMutation.isPending;

	const handleCreate = () => {
		resetForm();
		setShowForm(true);
	};

	const handleEdit = (shop: ShopOwnerResponse) => {
		setEditingId(String(shop.id));
		setName(shop.name ?? "");
		setDescription(shop.description ?? "");
		setShippingFee(String(shop.defaultShippingFee ?? 0));
		setError("");
		setShowForm(true);
	};

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();
		setError("");
		saveMutation.mutate();
	};

	const handleUpload = (id: string, file: File, type: "logo" | "banner") => {
		setError("");

		actionMutation.mutate(() =>
			type === "logo"
				? shopApi.updateLogo(id, file)
				: shopApi.updateBanner(id, file),
		);
	};

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid">
					<div className="d-flex justify-content-between align-items-center">
						<h1 className="mb-0 fs-3">Quản lý cửa hàng</h1>

						<button
							className="btn btn-primary"
							disabled={isBusy}
							onClick={handleCreate}
						>
							<i className="bi bi-plus-lg me-2"></i>
							Mở cửa hàng mới
						</button>
					</div>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					{error && <div className="alert alert-danger">{error}</div>}

					{showForm && (
						<div className="card card-primary card-outline mb-3">
							<div className="card-header">
								<h3 className="card-title">
									{editingId ? "Cập nhật cửa hàng" : "Đăng ký cửa hàng mới"}
								</h3>
							</div>

							<form onSubmit={handleSubmit}>
								<div className="card-body">
									<div className="mb-3">
										<label className="form-label">Tên cửa hàng</label>

										<input
											className="form-control"
											value={name}
											maxLength={180}
											required
											onChange={(e) => setName(e.target.value)}
										/>
									</div>

									<div className="mb-3">
										<label className="form-label">Mô tả</label>

										<textarea
											className="form-control"
											rows={4}
											maxLength={2000}
											value={description}
											onChange={(e) => setDescription(e.target.value)}
										/>
									</div>

									<div className="mb-3">
										<label className="form-label">
											Phí vận chuyển mặc định (VNĐ)
										</label>

										<input
											type="number"
											className="form-control"
											min={0}
											step={1}
											required
											value={shippingFee}
											onChange={(e) => setShippingFee(e.target.value)}
										/>
									</div>
								</div>

								<div className="card-footer d-flex gap-2">
									<button
										type="submit"
										className="btn btn-primary"
										disabled={isBusy}
									>
										{saveMutation.isPending ? "Đang lưu..." : "Lưu"}
									</button>

									<button
										type="button"
										className="btn btn-secondary"
										disabled={isBusy}
										onClick={resetForm}
									>
										Hủy
									</button>
								</div>
							</form>
						</div>
					)}

					<div className="card">
						<div className="card-header">
							<h3 className="card-title">
								Danh sách cửa hàng ({shops.length})
							</h3>
						</div>

						<div className="card-body table-responsive p-0">
							{isLoading ? (
								<div className="p-3">Đang tải...</div>
							) : isError ? (
								<div className="p-3 text-danger">
									Không thể tải danh sách cửa hàng.
								</div>
							) : shops.length === 0 ? (
								<div className="p-3">Bạn chưa có cửa hàng nào.</div>
							) : (
								<table className="table table-hover align-middle mb-0">
									<thead>
										<tr>
											<th>Logo</th>
											<th>Tên cửa hàng</th>
											<th>Phí vận chuyển</th>
											<th>Trạng thái</th>
											<th>Thao tác</th>
										</tr>
									</thead>

									<tbody>
										{shops.map((shop) => {
											const status = getShopStatus(shop.status);
											const id = String(shop.id);
											const suspended = shop.status === "Suspended";

											return (
												<tr key={id}>
													<td>
														{shop.logoUrl ? (
															<img
																src={shop.logoUrl}
																alt={shop.name}
																className="rounded"
																style={{
																	width: 55,
																	height: 55,
																	objectFit: "cover",
																}}
															/>
														) : (
															<i className="bi bi-shop fs-2"></i>
														)}
													</td>

													<td>
														<strong>{shop.name}</strong>

														<div className="text-secondary small">
															{shop.description}
														</div>

														{shop.rejectionReason && (
															<div className="text-danger small">
																Lý do: {shop.rejectionReason}
															</div>
														)}
													</td>

													<td>
														{formatCurrency(shop.defaultShippingFee ?? 0)}
													</td>

													<td>
														<span className={`badge text-bg-${status.color}`}>
															{status.label}
														</span>
													</td>

													<td>
														<div className="d-flex gap-2 flex-wrap">
															<button
																className="btn btn-sm btn-primary"
																disabled={isBusy || suspended}
																onClick={() => handleEdit(shop)}
															>
																<i className="bi bi-pencil me-1"></i>
																Sửa
															</button>

															<label
																className={`btn btn-sm btn-outline-secondary ${
																	isBusy || suspended ? "disabled" : ""
																}`}
															>
																Logo
																<input
																	type="file"
																	accept="image/*"
																	hidden
																	disabled={isBusy || suspended}
																	onChange={(e) => {
																		const file = e.target.files?.[0];

																		if (file) {
																			handleUpload(id, file, "logo");
																		}

																		e.target.value = "";
																	}}
																/>
															</label>

															<label
																className={`btn btn-sm btn-outline-secondary ${
																	isBusy || suspended ? "disabled" : ""
																}`}
															>
																Banner
																<input
																	type="file"
																	accept="image/*"
																	hidden
																	disabled={isBusy || suspended}
																	onChange={(e) => {
																		const file = e.target.files?.[0];

																		if (file) {
																			handleUpload(id, file, "banner");
																		}

																		e.target.value = "";
																	}}
																/>
															</label>

															{shop.status === "Rejected" && (
																<button
																	className="btn btn-sm btn-warning"
																	disabled={isBusy}
																	onClick={() => {
																		setError("");

																		actionMutation.mutate(() =>
																			shopApi.resubmitShop(id),
																		);
																	}}
																>
																	Gửi duyệt lại
																</button>
															)}
														</div>
													</td>
												</tr>
											);
										})}
									</tbody>
								</table>
							)}
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
