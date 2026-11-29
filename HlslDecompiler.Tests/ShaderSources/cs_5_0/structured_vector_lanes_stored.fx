RWStructuredBuffer<float4> a : register(u0);
RWStructuredBuffer<float3> b : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	a[sv_dispatchthreadid.x].xyz = float3(1, 2, 3);
	b[sv_dispatchthreadid.x].yz = 0.5 * (float2)sv_dispatchthreadid.xy;
}
