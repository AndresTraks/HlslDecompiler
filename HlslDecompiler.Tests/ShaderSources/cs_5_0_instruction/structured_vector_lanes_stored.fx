RWStructuredBuffer<float4> a : register(u0);
RWStructuredBuffer<float3> b : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 r0;
	a[sv_dispatchthreadid.x].xyz = float3(1, 2, 3);
	r0 = (float2)(uint2)sv_dispatchthreadid.xy;
	r0 = r0.xy * float2(0.5, 0.5);
	b[sv_dispatchthreadid.x].yz = r0.xy;
}
