struct PS_IN
{
	nointerpolation int i : I;
	nointerpolation int j : J;
};

int main(PS_IN i) : SV_Target
{
	int4 x0[3];
	int4 x1[3];

	x0[0].x = 1;
	x0[1].x = 2;
	x0[2].x = 3;
	x1[0].x = 4;
	x1[1].x = 5;
	x1[2].x = 6;
	return x1[i.j].x + x0[i.i].x;
}
