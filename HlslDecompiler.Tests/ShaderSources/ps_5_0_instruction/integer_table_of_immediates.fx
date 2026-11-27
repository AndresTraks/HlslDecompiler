struct PS_IN
{
	nointerpolation int i : I;
	nointerpolation int j : J;
};

int main(PS_IN i) : SV_Target
{
	int o;

	int2 r0;
	int4 x0[3];
	int4 x1[3];
	x0[0].x = 1;
	x0[1].x = 2;
	x0[2].x = 3;
	x1[0].x = 4;
	x1[1].x = 5;
	x1[2].x = 6;
	r0 = int2(i.i, i.j);
	r0.x = x0[r0.x].x;
	r0.y = x1[r0.y].x;
	o = r0.y + r0.x;

	return o;
}
