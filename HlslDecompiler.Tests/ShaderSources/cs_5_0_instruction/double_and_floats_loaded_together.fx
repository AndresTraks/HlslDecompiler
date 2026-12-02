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
	int4 r0;
	double d0;
	float r1;
	r0.x = sv_dispatchthreadid.x;
	r0.y = 12;
	InterlockedAdd(data[r0.x].u[2], 1);
	d0 = data[sv_dispatchthreadid.x].d;
	r0.zw = asint(data[sv_dispatchthreadid.x].v.xy);
	r1 = (float)d0;
	r0.y = asint(data[sv_dispatchthreadid.x].f);
	r0.x = asint(data[sv_dispatchthreadid.x].v.z);
	r0 = asint(asfloat(r0.zwxy) + r1.x);
	result[sv_dispatchthreadid.x] = asfloat(r0);
}
