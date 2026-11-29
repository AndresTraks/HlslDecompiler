uint c;

RWBuffer<float> u : register(u1);

struct PS_OUT
{
	float sv_target : SV_Target;
};

PS_OUT main()
{
	PS_OUT o;

	if (c != 0) {
		u[1] = 1;
		o.sv_target = 1;
	} else {
		o.sv_target = 0;
	}
	if (c > 5) {
		u[2] = 1;
		o.sv_target = 4;
	}

	return o;
}
