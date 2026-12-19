Buffer<float> a;
Buffer<float> b;
Buffer<float> c;
RWBuffer<float> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0;
	if (b.Load(sv_dispatchthreadid.x).x != 0) {
		t0 = a.Load(sv_dispatchthreadid.x).x;
	} else {
		t0 = 0;
	}
	if (c.Load(sv_dispatchthreadid.x).x != 0) {
		o[sv_dispatchthreadid.x] = t0;
	}
}
