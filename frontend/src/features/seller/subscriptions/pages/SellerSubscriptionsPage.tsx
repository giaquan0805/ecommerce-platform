import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	sellerSubscriptionApi,
	type AIPackageResponse,
} from "../api/sellerSubscriptionApi";
import { useSellerShop } from "../../context/SellerShopContext";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import { getApiError } from "../../../../shared/utils/getApiError";
import {
	getAISubscriptionStatus,
	getAIPaymentStatus,
} from "../../../../shared/utils/aiSubscriptionStatus";
import { Link } from "react-router";

const formatDate = (value?: string | null) =>
	value ? new Date(value).toLocaleString("vi-VN") : "—";

export const SellerSubscriptionsPage = () => {
	const { shopId, selectedShop, isLoading } = useSellerShop();

	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [error, setError] = useState("");
	const [message, setMessage] = useState("");

	const currentQuery = useQuery({
		queryKey: ["seller-ai-current", shopId],
		queryFn: () => sellerSubscriptionApi.getCurrentSubscription(shopId!),
		enabled: Boolean(shopId),
		refetchOnMount: "always",
	});

	const packagesQuery = useQuery({
		queryKey: ["ai-packages"],

		queryFn: sellerSubscriptionApi.getPackages,

		enabled: Boolean(shopId),
	});

	const historyQuery = useQuery({
		queryKey: ["seller-ai-subscriptions", shopId, page],

		queryFn: () => sellerSubscriptionApi.getSubscriptions(shopId!, page, 10),

		enabled: Boolean(shopId),
	});

	const current = currentQuery.data;
	const packages = packagesQuery.data ?? [];
	const subscriptions = historyQuery.data?.items ?? [];

	const mutation = useMutation({
		mutationFn: (action: () => Promise<unknown>) => action(),

		onSuccess: async () => {
			await queryClient.invalidateQueries();

			setError("");
			setMessage("Thao tác thành công.");
		},

		onError: async (error) => {
			setMessage("");
			setError(getApiError(error));

			await currentQuery.refetch();
		},
	});

	const isBusy = mutation.isPending;

	const canPurchase =
		Boolean(shopId) &&
		selectedShop?.status === "Active" &&
		currentQuery.isSuccess &&
		!currentQuery.isFetching &&
		current === null &&
		!isBusy;

	const totalCredits = Number(current?.totalCredits ?? 0);
	const usedCredits = Number(current?.usedCount ?? 0);

	const usagePercent =
		totalCredits > 0 ? Math.min(100, (usedCredits / totalCredits) * 100) : 0;

	const handlePurchase = (pkg: AIPackageResponse) => {
		if (!canPurchase || pkg.id == null) {
			return;
		}

		const confirmed = window.confirm(
			`Bạn có muốn đăng ký gói ${pkg.name} với giá ${formatCurrency(
				pkg.price ?? 0,
			)} và thanh toán qua VietQR không?`,
		);

		if (!confirmed) {
			return;
		}

		setError("");
		setMessage("");

		mutation.mutate(() =>
			sellerSubscriptionApi.createSubscription(shopId!, {
				aiPackageId: String(pkg.id),
			}),
		);
	};

	const handleCancel = (id: string) => {
		if (!window.confirm("Bạn có chắc muốn hủy đăng ký gói AI?")) {
			return;
		}

		setError("");
		setMessage("");

		mutation.mutate(() =>
			sellerSubscriptionApi.cancelSubscription(shopId!, id),
		);
	};

	if (isLoading) {
		return <div className="p-3">Đang tải cửa hàng...</div>;
	}

	if (!shopId) {
		return (
			<div className="alert alert-warning m-3">Vui lòng chọn cửa hàng.</div>
		);
	}

	return (
		<>
			<div className="app-content-header">
				<div className="container-fluid d-flex justify-content-between align-items-center">
					<h1 className="mb-0 fs-3">Quản lý gói AI</h1>

					<button
						className="btn btn-outline-primary"
						disabled={
							isBusy ||
							currentQuery.isFetching ||
							historyQuery.isFetching ||
							packagesQuery.isFetching
						}
						onClick={() => {
							void Promise.all([
								currentQuery.refetch(),
								historyQuery.refetch(),
								packagesQuery.refetch(),
							]);
						}}
					>
						<i className="bi bi-arrow-clockwise me-2"></i>
						Làm mới
					</button>
				</div>
			</div>

			<div className="app-content">
				<div className="container-fluid">
					{error && <div className="alert alert-danger">{error}</div>}

					{message && <div className="alert alert-success">{message}</div>}

					{/* Gói AI hiện tại */}
					<div className="card card-primary card-outline">
						<div className="card-header">
							<h3 className="card-title">Gói AI hiện tại</h3>
						</div>

						<div className="card-body">
							{currentQuery.isPending ? (
								<div>Đang tải...</div>
							) : currentQuery.isError ? (
								<div className="text-danger">
									Không thể tải gói AI hiện tại.
								</div>
							) : !current ? (
								<div className="alert alert-info mb-0">
									Cửa hàng chưa có gói AI đang hoạt động hoặc đang chờ thanh
									toán.
								</div>
							) : (
								<>
									<div className="d-flex justify-content-between align-items-center gap-2 mb-3">
										<div>
											<h4 className="mb-2">{current.packageName}</h4>

											<span
												className={`badge text-bg-${
													getAISubscriptionStatus(current.status).color
												}`}
											>
												{getAISubscriptionStatus(current.status).label}
											</span>
										</div>

										<div className="text-end">
											<strong className="fs-5 text-primary">
												{formatCurrency(current.price ?? 0)}
											</strong>

											<div className="small text-secondary">
												{current.durationDays} ngày
											</div>
										</div>
									</div>

									{current.status === "PendingPayment" ? (
										<>
											<div className="alert alert-warning">
												Gói AI đang chờ thanh toán. Gói sẽ được tự động kích
												hoạt sau khi thanh toán thành công.
											</div>

											{current.payment?.paymentOrderCode != null &&
												current.id != null &&
												current.payment?.status === "Pending" && (
													<Link
														to={`/seller/subscriptions/payment-result/${shopId}/${current.id}`}
														className="btn btn-primary"
													>
														<i className="bi bi-qr-code me-2" />
														Tiếp tục thanh toán
													</Link>
												)}

											{current.payment?.paymentOrderCode == null && (
												<>
													<p className="text-muted">
														Đăng ký này chưa được liên kết với PayOS. Vui lòng
														hủy và đăng ký lại.
													</p>

													<button
														className="btn btn-outline-danger"
														disabled={
															isBusy ||
															current.id == null ||
															current.payment?.status !== "Pending"
														}
														onClick={() => handleCancel(String(current.id))}
													>
														Hủy đăng ký
													</button>
												</>
											)}
										</>
									) : (
										<>
											<div className="row g-3">
												<div className="col-md-3">
													<div className="small-box text-bg-primary mb-0">
														<div className="inner">
															<h3>{current.totalCredits ?? 0}</h3>
															<p>Tổng lượt</p>
														</div>
													</div>
												</div>

												<div className="col-md-3">
													<div className="small-box text-bg-secondary mb-0">
														<div className="inner">
															<h3>{current.usedCount ?? 0}</h3>
															<p>Đã sử dụng</p>
														</div>
													</div>
												</div>

												<div className="col-md-3">
													<div className="small-box text-bg-warning mb-0">
														<div className="inner">
															<h3>{current.reservedCount ?? 0}</h3>
															<p>Đang xử lý</p>
														</div>
													</div>
												</div>

												<div className="col-md-3">
													<div className="small-box text-bg-success mb-0">
														<div className="inner">
															<h3>{current.availableCredits ?? 0}</h3>
															<p>Lượt khả dụng</p>
														</div>
													</div>
												</div>
											</div>

											<div className="mt-4">
												<div className="d-flex justify-content-between mb-2">
													<strong>Tiến độ sử dụng</strong>

													<span>{usagePercent.toFixed(1)}%</span>
												</div>

												<div className="progress">
													<div
														className="progress-bar bg-primary"
														style={{
															width: `${usagePercent}%`,
														}}
													/>
												</div>
											</div>

											<div className="row mt-3">
												<div className="col-md-6">
													<strong>Ngày bắt đầu:</strong>{" "}
													{formatDate(current.startDate)}
												</div>

												<div className="col-md-6">
													<strong>Ngày hết hạn:</strong>{" "}
													{formatDate(current.endDate)}
												</div>
											</div>
										</>
									)}
								</>
							)}
						</div>
					</div>

					{/* Các gói AI có thể đăng ký */}
					<div className="card">
						<div className="card-header">
							<h3 className="card-title">Các gói AI</h3>
						</div>

						<div className="card-body">
							{current && (
								<div className="alert alert-info">
									Mỗi cửa hàng chỉ có thể đăng ký một gói AI đang hoạt động hoặc
									chờ thanh toán tại một thời điểm.
								</div>
							)}

							{selectedShop?.status !== "Active" && (
								<div className="alert alert-warning">
									Chỉ cửa hàng đang hoạt động mới được đăng ký gói AI.
								</div>
							)}

							{packagesQuery.isPending ? (
								<div>Đang tải danh sách gói...</div>
							) : packagesQuery.isError ? (
								<div className="text-danger">
									Không thể tải danh sách gói AI.
								</div>
							) : packages.length === 0 ? (
								<div>Chưa có gói AI nào được mở bán.</div>
							) : (
								<div className="row g-3">
									{packages.map((pkg) => (
										<div className="col-md-6 col-xl-4" key={pkg.id}>
											<div className="card card-primary card-outline h-100 mb-0">
												<div className="card-body text-center d-flex flex-column">
													<h4>{pkg.name}</h4>

													<h2 className="text-primary my-3">
														{formatCurrency(pkg.price ?? 0)}
													</h2>

													<p>{pkg.description}</p>

													<div className="border-top pt-3">
														<p>
															<i className="bi bi-check-circle text-success me-2"></i>
															{pkg.totalCredits} lượt thử đồ
														</p>

														<p>
															<i className="bi bi-calendar-check text-success me-2"></i>
															Thời hạn {pkg.durationDays} ngày
														</p>
													</div>

													<button
														className="btn btn-primary w-100 mt-auto"
														disabled={!canPurchase}
														onClick={() => handlePurchase(pkg)}
													>
														{isBusy ? "Đang xử lý..." : "Đăng ký gói"}
													</button>
												</div>
											</div>
										</div>
									))}
								</div>
							)}
						</div>
					</div>

					{/* Lịch sử đăng ký */}
					<div className="card">
						<div className="card-header">
							<h3 className="card-title">Lịch sử đăng ký gói AI</h3>
						</div>

						<div className="card-body table-responsive p-0">
							{historyQuery.isPending ? (
								<div className="p-3">Đang tải lịch sử...</div>
							) : historyQuery.isError ? (
								<div className="p-3 text-danger">
									Không thể tải lịch sử đăng ký.
								</div>
							) : subscriptions.length === 0 ? (
								<div className="p-3">Chưa có lịch sử đăng ký.</div>
							) : (
								<table className="table table-hover align-middle mb-0">
									<thead>
										<tr>
											<th>Mã đăng ký</th>
											<th>Gói AI</th>
											<th>Giá</th>
											<th>Lượt đã dùng</th>
											<th>Ngày đăng ký</th>
											<th>Ngày hết hạn</th>
											<th>Trạng thái</th>
											<th>Thanh toán</th>
										</tr>
									</thead>

									<tbody>
										{subscriptions.map((item) => {
											const status = getAISubscriptionStatus(item.status);

											const paymentStatus = getAIPaymentStatus(
												item.payment?.status,
											);

											return (
												<tr key={item.id}>
													<td>#{item.id}</td>

													<td>
														<strong>{item.packageName}</strong>
													</td>

													<td>{formatCurrency(item.price ?? 0)}</td>

													<td>
														{item.usedCount ?? 0}/{item.totalCredits ?? 0}
													</td>

													<td>{formatDate(item.createdAt)}</td>

													<td>{formatDate(item.endDate)}</td>

													<td>
														<span className={`badge text-bg-${status.color}`}>
															{status.label}
														</span>
													</td>

													<td>
														<span
															className={`badge text-bg-${paymentStatus.color}`}
														>
															{paymentStatus.label}
														</span>
													</td>
												</tr>
											);
										})}
									</tbody>
								</table>
							)}
						</div>

						<div className="card-footer d-flex justify-content-end align-items-center gap-2">
							<button
								className="btn btn-sm btn-outline-secondary"
								disabled={
									!historyQuery.data?.hasPreviousPage || historyQuery.isPending
								}
								onClick={() => setPage((prev) => prev - 1)}
							>
								Trước
							</button>

							<span>
								Trang {page}/
								{Math.max(1, Number(historyQuery.data?.totalPages ?? 0))}
							</span>

							<button
								className="btn btn-sm btn-outline-secondary"
								disabled={
									!historyQuery.data?.hasNextPage || historyQuery.isPending
								}
								onClick={() => setPage((prev) => prev + 1)}
							>
								Sau
							</button>
						</div>
					</div>
				</div>
			</div>
		</>
	);
};
