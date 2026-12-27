const orderStatusLabels: Record<string, string> = {
	Pending: "Chờ xác nhận",
	Confirmed: "Đã xác nhận",
	Shipping: "Đang giao hàng",
	Delivered: "Đã giao hàng",
	Completed: "Hoàn thành",
	Cancelled: "Đã hủy",
};

const paymentStatusLabels: Record<string, string> = {
	Pending: "Chưa thanh toán",
	Paid: "Đã thanh toán",
	Failed: "Thanh toán thất bại",
	Cancelled: "Đã hủy",
	PendingRefund: "Chờ hoàn tiền",
	Refunded: "Đã hoàn tiền",
};

export const getOrderStatusLabel = (status?: string) => {
	return orderStatusLabels[status ?? ""] ?? status ?? "Không xác định";
};

export const getPaymentStatusLabel = (status?: string) => {
	return paymentStatusLabels[status ?? ""] ?? status ?? "Không xác định";
};
