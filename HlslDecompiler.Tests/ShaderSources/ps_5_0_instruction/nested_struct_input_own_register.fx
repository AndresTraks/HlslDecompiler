struct PS_IN
{
	float foo : FOO;
	float baz : BAZ;
	float kfoo[1] : KFOO;
};

float main(PS_IN i) : SV_Target
{
	float o;

	float r0;
	r0 = i.foo + i.kfoo[0];
	o = r0.x + i.baz;

	return o;
}
