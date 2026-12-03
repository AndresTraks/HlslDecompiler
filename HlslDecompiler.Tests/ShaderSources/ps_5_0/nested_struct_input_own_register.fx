struct PS_IN
{
	float foo : FOO;
	float baz : BAZ;
	float kfoo[1] : KFOO;
};

float main(PS_IN i) : SV_Target
{
	return i.foo + i.kfoo[0] + i.baz;
}
