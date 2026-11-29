Buffer<float> a;
Buffer<float> b;
Buffer<float> c;
RWBuffer<float> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int t0 = (b.Load(sv_dispatchthreadid.x).x != 0 ? -1 : 0);
	if (t0 != 0) {
		t0 = asint(a.Load(sv_dispatchthreadid.x).x);
	}
	if (c.Load(sv_dispatchthreadid.x).x != 0) {
		o[sv_dispatchthreadid.x] = asfloat(t0);
	}
}
