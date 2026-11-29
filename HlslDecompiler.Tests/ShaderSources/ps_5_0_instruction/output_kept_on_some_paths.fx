uint c;

RWBuffer<float> u : register(u1);

struct PS_OUT
{
	float sv_target : SV_Target;
};

PS_OUT main()
{
	PS_OUT o;

	int r0;
	if (c != 0) {
		u[1] = float4(1, 1, 1, 1);
		o.sv_target = 1;
	} else {
		o.sv_target = 0;
	}
	r0 = (5 < c) ? -1 : 0;
	if (r0.x != 0) {
		u[2] = float4(1, 1, 1, 1);
		o.sv_target = 4;
	}

	return o;
}
