StructuredBuffer<float4> In : register(t0);
RWStructuredBuffer<float4> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	float2 r1;
	r0 = In[sv_dispatchthreadid.x];
	r1.x = dot(r0.xyz, r0.xyz);
	r1.x = r1.x + 0.00100000005;
	r0.w = r0.w * r1.x;
	r1.x = sqrt(r1.x);
	r1.x = 1 / r1.x;
	r0.w = 1 / r0.w;
	r0.xyz = r0.xyz * r0.www + r0.zxy;
	r1.y = r1.x * r1.x;
	r0.w = r1.x * r1.y;
	Out[sv_dispatchthreadid.x] = r0;
}
