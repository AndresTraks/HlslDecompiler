RWStructuredBuffer<double> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	double d0;
	double d1;
	d0 = 0;
	r0.z = 0;
	while (true) {
		r0.w = ((uint)r0.z >= sv_dispatchthreadid.x) ? -1 : 0;
		if (r0.w != 0) break;
		d1 = (double)r0.z;
		d1 = d1 * 0.5;
		d0 = d0 + d1;
		r0.z = r0.z + 1;
	}
	o[sv_dispatchthreadid.x] = d0;
}
