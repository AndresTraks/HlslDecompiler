struct Mixed
{
	float f;
	uint u[4];
	double d;
	float3 v;
};

RWStructuredBuffer<Mixed> data : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	InterlockedAdd(data[sv_dispatchthreadid.x].u[2], 1);
	double t0 = data[sv_dispatchthreadid.x].d;
	float t1 = data[sv_dispatchthreadid.x].f;
	float2 t2 = data[sv_dispatchthreadid.x].v.xy;
	float t3 = data[sv_dispatchthreadid.x].v.z;
	result[sv_dispatchthreadid.x] = float4(t2, t3, t1) + (float)t0;
}
