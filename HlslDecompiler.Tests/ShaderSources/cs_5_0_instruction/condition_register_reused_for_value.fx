Buffer<float> a;
Buffer<float> b;
Buffer<float> c;
RWBuffer<float> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int2 r0;
	r0.x = asint(b.Load(sv_dispatchthreadid.x).x);
	r0.x = (asfloat(r0.x) != 0) ? -1 : 0;
	if (r0.x != 0) {
		r0.x = asint(a.Load(sv_dispatchthreadid.x).x);
	}
	r0.y = asint(c.Load(sv_dispatchthreadid.x).x);
	r0.y = (asfloat(r0.y) != 0) ? -1 : 0;
	if (r0.y != 0) {
		o[sv_dispatchthreadid.x] = asfloat(r0.x);
	}
}
