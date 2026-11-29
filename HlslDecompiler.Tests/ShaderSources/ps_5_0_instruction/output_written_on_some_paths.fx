RWBuffer<float> u : register(u1);

struct PS_IN
{
	float2 a : A;
	nointerpolation int3 b : B;
};

struct PS_OUT
{
	float sv_target : SV_Target;
};

PS_OUT main(PS_IN i)
{
	PS_OUT o;

	int r0;
	r0 = (i.b.x == 1) ? -1 : 0;
	if (r0.x != 0) {
		o.sv_target = i.a.x + 5;
	} else {
		if (i.b.z != 0) {
			u[i.b.y] = i.a.x;
			o.sv_target = i.a.y + -77;
		}
	}

	return o;
}
