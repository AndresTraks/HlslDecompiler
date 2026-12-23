cbuffer C : register(b0)
{
	float k;
};

struct Q
{
	float4 v[2];
	uint count;
	float3 pad;
};

RWStructuredBuffer<Q> qs : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = qs[sv_dispatchthreadid.x].v[1];
	uint t1 = qs[sv_dispatchthreadid.x].count + 1;
	qs[sv_dispatchthreadid.x].v[0] = t0 * k;
	qs[sv_dispatchthreadid.x].v[1] = t0 * k + t0;
	qs[sv_dispatchthreadid.x].count = t1;
}
