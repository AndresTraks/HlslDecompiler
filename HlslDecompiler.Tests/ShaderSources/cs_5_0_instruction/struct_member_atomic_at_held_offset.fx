struct Mixed
{
	double d;
	float f;
	uint u[4];
	float3 v;
};

RWStructuredBuffer<Mixed> data : register(u0);
RWStructuredBuffer<float4> result : register(u1);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float3 r1;
	double d1;
	r0.x = sv_dispatchthreadid.x;
	r0.y = 20;
	InterlockedAdd(data[r0.x].u[2], 1);
	r0.xyz = asint(data[sv_dispatchthreadid.x].v);
	d1 = data[sv_dispatchthreadid.x].d;
	r1.z = data[sv_dispatchthreadid.x].f;
	r0.w = asint(r1.z);
	r1.x = (float)d1;
	r0 = asint(asfloat(r0) + r1.x);
	result[sv_dispatchthreadid.x] = asfloat(r0);
}
