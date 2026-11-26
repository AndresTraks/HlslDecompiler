cbuffer C : register(b0)
{
	int k;
	float4 f;
};

RWStructuredBuffer<int4> u : register(u0);

[numthreads(1, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int t0;
	switch (k) {
		case 1:
			t0 = 1;
			break;
		default:
			t0 = 0;
			break;
	}
	float4 t1 = ceil((float)sv_dispatchthreadid.x * f);
	int4 t2 = k < 2 ? (uint4)t1 & 1 : t0;
	t0 = (all(t1 == 1) && (k < 2 || t0 == 1) ? -1 : 0);
	if (t0 == 0) {
		u[sv_dispatchthreadid.x] = (int4)(0.5 * t1) + (t2 == 1 ? 1 : 0);
	}
	u[sv_dispatchthreadid.x + 1] = t0 + t2;
}
