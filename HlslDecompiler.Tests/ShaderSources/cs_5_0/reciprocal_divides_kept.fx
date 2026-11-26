StructuredBuffer<float4> In : register(t0);
RWStructuredBuffer<float4> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = In[sv_dispatchthreadid.x].xyz;
	float t1 = dot(t0, t0) + 0.00100000005;
	float t2 = 1 / (In[sv_dispatchthreadid.x].w * t1);
	float t3 = 1 / sqrt(t1);
	Out[sv_dispatchthreadid.x] = float4(t0 * t2 + t0.zxy, t3 * (t3 * t3));
}
