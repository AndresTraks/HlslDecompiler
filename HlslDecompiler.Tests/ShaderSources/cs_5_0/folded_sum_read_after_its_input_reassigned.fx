cbuffer c : register(b0)
{
	uint n;
};

StructuredBuffer<float4> t : register(t0);
RWStructuredBuffer<float4> o : register(u0);
RWStructuredBuffer<float4> p : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = t[sv_dispatchthreadid.x].x;
	if (n != 0) {
		float t1 = 2 * t[sv_dispatchthreadid.x + 1].x + t0;
		t0 = 0.25 * t1;
		o[sv_dispatchthreadid.x] = t1 < 0.00999999978 ? 3 * t1 : sqrt(t1);
		float t2 = t[sv_dispatchthreadid.x + 1].x;
		p[sv_dispatchthreadid.x] = 2 * t2;
	}
	p[sv_dispatchthreadid.x + 64] = t0;
}
