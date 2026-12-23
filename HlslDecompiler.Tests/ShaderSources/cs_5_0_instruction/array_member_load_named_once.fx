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
	float4 r0;
	int r1;
	float4 r2;
	r0 = qs[sv_dispatchthreadid.x].v[1];
	r1 = qs[sv_dispatchthreadid.x].count;
	r1 = r1.x + 1;
	r2 = r0 * k;
	r0 = r0 * k + r0;
	qs[sv_dispatchthreadid.x].v[0] = r2.xyzw;
	qs[sv_dispatchthreadid.x].v[1] = r0.xyzw;
	qs[sv_dispatchthreadid.x].count = r1.x;
}
