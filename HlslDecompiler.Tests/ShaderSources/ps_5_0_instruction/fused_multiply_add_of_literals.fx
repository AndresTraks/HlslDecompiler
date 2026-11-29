float main() : SV_Target
{
	float o;

	double d0;
	d0 = fma(1.5L, 2, 0.25);
	o = (float)d0;

	return o;
}
