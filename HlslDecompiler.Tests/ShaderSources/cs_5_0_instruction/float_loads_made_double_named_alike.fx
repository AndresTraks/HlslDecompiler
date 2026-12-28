StructuredBuffer<float> src : register(t0);
RWStructuredBuffer<double> acc : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	double2 d0;
	double d1;
	r0.x = sv_dispatchthreadid.x + 1;
	r0.x = asint(src[r0.x]);
	r0.z = asint(src[sv_dispatchthreadid.x]);
	d0 = (double2)asfloat(r0.xz);
	d1 = -(d0.x) + d0.y;
	d0.x = d0.x * d0.y;
	d0.y = d1 * 0.5;
	d0.x = d0.y + d0.x;
	acc[sv_dispatchthreadid.x] = d0.x;
}
