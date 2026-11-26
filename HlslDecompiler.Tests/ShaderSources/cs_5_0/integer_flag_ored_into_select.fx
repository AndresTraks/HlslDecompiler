cbuffer c : register(b0)
{
	int k;
};

StructuredBuffer<int4> t : register(t1);
RWStructuredBuffer<int4> u : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 t0 = t[sv_dispatchthreadid.x].xyz;
	u[sv_dispatchthreadid.x] = int4((k >= 15 ? 1 : 0) | (t0 ? 0 : 1) ? t0 + 7 : (t0 << k) >> 16, 0);
}
