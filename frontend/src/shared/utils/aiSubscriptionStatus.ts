export const getAISubscriptionStatus = (status?: string) => {
	switch (status) {
		case "PendingPayment":
			return { label: "Chờ thanh toán", color: "warning" };

		case "Active":
			return { label: "Đang hoạt động", color: "success" };

		case "Expired":
			return { label: "Hết hạn", color: "secondary" };

		case "Exhausted":
			return { label: "Hết lượt sử dụng", color: "danger" };

		case "Cancelled":
			return { label: "Đã hủy", color: "danger" };

		default:
			return {
				label: status ?? "Không xác định",
				color: "secondary",
			};
	}
};

export const getAIPaymentStatus = (status?: string) => {
	switch (status) {
		case "Pending":
			return { label: "Chờ thanh toán", color: "warning" };

		case "Paid":
			return { label: "Đã thanh toán", color: "success" };

		case "Rejected":
			return { label: "Bị từ chối", color: "danger" };

		case "Cancelled":
			return { label: "Đã hủy", color: "secondary" };

		case "Failed":
			return { label: "Thất bại", color: "danger" };

		case "PendingRefund":
			return { label: "Chờ hoàn tiền", color: "warning" };

		case "Refunded":
			return { label: "Đã hoàn tiền", color: "success" };

		default:
			return {
				label: status ?? "Không xác định",
				color: "secondary",
			};
	}
};
