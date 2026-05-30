import {
  AppBar, Box, Button, Drawer, IconButton, List, ListItemButton, ListItemIcon,
  ListItemText, Menu, MenuItem, Toolbar, Typography, Avatar, Divider,
} from '@mui/material';
import {
  Menu as MenuIcon, RestaurantMenu, FitnessCenter, MenuBook,
  Public, CloudUpload, AdminPanelSettings, Dashboard,
  Logout, AccountCircle, EventNote, ShoppingCart, Groups,
  ChurchOutlined, Psychology, GridOn, PhotoLibrary, AutoStories,
  ArrowBack,
} from '@mui/icons-material';
import { ReactNode, useState } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';

const drawerWidth = 240;

interface NavItem {
  label: string;
  path: string;
  icon: ReactNode;
  adminOnly?: boolean;
}

const items: NavItem[] = [
  { label: 'Dashboard', path: '/tlife', icon: <Dashboard /> },
  { label: 'Meal Plans', path: '/tlife/meal-plans', icon: <EventNote /> },
  { label: 'Grocery Lists', path: '/tlife/grocery-lists', icon: <ShoppingCart /> },
  { label: 'Food Library', path: '/tlife/foods', icon: <MenuBook /> },
  { label: 'Global Foods', path: '/tlife/global-foods', icon: <Public /> },
  { label: 'Meals', path: '/tlife/meals', icon: <RestaurantMenu /> },
  { label: 'Workouts', path: '/tlife/workouts', icon: <FitnessCenter /> },
  { label: 'Progress Photos', path: '/tlife/photos', icon: <PhotoLibrary /> },
  { label: 'Diary', path: '/tlife/diary', icon: <AutoStories /> },
  { label: 'Community', path: '/tlife/groups', icon: <Groups /> },
  { label: 'The Steeple', path: '/tlife/steeple', icon: <ChurchOutlined /> },
  { label: 'Mental Challenges', path: '/tlife/mind', icon: <Psychology /> },
  { label: 'Backup / Restore', path: '/tlife/backup', icon: <CloudUpload /> },
  { label: 'Admin: Users', path: '/tlife/admin/users',
    icon: <AdminPanelSettings />, adminOnly: true },
  { label: 'Admin: Crosswords', path: '/tlife/admin/crosswords',
    icon: <GridOn />, adminOnly: true },
];

// Subset shown as horizontal pills in the AppBar so the four most-used
// destinations (covering the body/community/spirit/mind pillars) are one
// click away on desktop without opening the drawer.
const primaryNav: NavItem[] = [
  { label: 'Workouts', path: '/tlife/workouts', icon: <FitnessCenter /> },
  { label: 'Meal Plans', path: '/tlife/meal-plans', icon: <EventNote /> },
  { label: 'Community', path: '/tlife/groups', icon: <Groups /> },
  { label: 'Steeple', path: '/tlife/steeple', icon: <ChurchOutlined /> },
  { label: 'Mind', path: '/tlife/mind', icon: <Psychology /> },
];

export function Layout({ children }: { children: ReactNode }) {
  const { auth, isAdmin, signOut } = useAuth();
  const nav = useNavigate();
  const loc = useLocation();
  const [drawerOpen, setDrawerOpen] = useState(true);
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null);

  const visibleItems = items.filter((i) => !i.adminOnly || isAdmin);

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh' }}>
      <AppBar
        position="sticky"
        sx={{
          top: 'var(--og-navbar-height, 64px)',
          mt: 'var(--og-subnav-gap, 24px)',
          mx: 2,
          width: 'auto',
          borderRadius: 3.5,
          zIndex: (t) => t.zIndex.drawer + 1,
        }}
      >
        <Toolbar>
          <IconButton
            color="inherit"
            edge="start"
            onClick={() => setDrawerOpen((v) => !v)}
            sx={{ mr: 2 }}
          >
            <MenuIcon />
          </IconButton>
          <Button
            color="inherit"
            startIcon={<ArrowBack />}
            onClick={() => nav('/')}
            sx={{ textTransform: 'none', mr: 2, opacity: 0.9 }}
          >
            OrdinaryGeeks
          </Button>
          <Box
            onClick={() => nav('/tlife')}
            sx={{
              display: 'flex',
              alignItems: 'center',
              gap: 1.5,
              cursor: 'pointer',
              mr: 3,
            }}
          >
            <Box
              component="img"
              src="/images/transformationworkoutlife.png"
              alt="TransformativeLife"
              sx={{
                height: 40,
                width: 40,
                borderRadius: '50%',
                objectFit: 'cover',
                bgcolor: 'common.white',
                p: '2px',
              }}
            />
            <Typography variant="h6" sx={{ fontWeight: 600 }}>
              Transformative Life
            </Typography>
          </Box>

          {/* Horizontal quick-nav so the top destinations are always one
              click away even when the drawer is collapsed. Hidden on small
              screens where the drawer is the primary nav anyway. */}
          <Box
            sx={{
              flexGrow: 1,
              display: { xs: 'none', md: 'flex' },
              gap: 0.5,
              ml: 1,
            }}
          >
            {primaryNav.map((it) => (
              <Button
                key={it.path}
                color="inherit"
                onClick={() => nav(it.path)}
                sx={{
                  textTransform: 'none',
                  fontWeight:
                    loc.pathname === it.path
                      || (it.path !== '/tlife' && loc.pathname.startsWith(it.path))
                      ? 700 : 400,
                  borderBottom:
                    loc.pathname === it.path
                      || (it.path !== '/tlife' && loc.pathname.startsWith(it.path))
                      ? '2px solid currentColor'
                      : '2px solid transparent',
                  borderRadius: 0,
                  px: 1.25,
                }}
              >
                {it.label}
              </Button>
            ))}
          </Box>
          <Box sx={{ flexGrow: { xs: 1, md: 0 } }} />

          <IconButton color="inherit"
            onClick={(e) => setMenuAnchor(e.currentTarget)}>
            <Avatar sx={{ width: 32, height: 32, bgcolor: 'secondary.main' }}>
              {(auth?.displayName?.[0] ?? auth?.email[0] ?? '?').toUpperCase()}
            </Avatar>
          </IconButton>
          <Menu
            anchorEl={menuAnchor}
            open={Boolean(menuAnchor)}
            onClose={() => setMenuAnchor(null)}
          >
            <MenuItem disabled>
              <ListItemIcon><AccountCircle /></ListItemIcon>
              {auth?.email}
            </MenuItem>
            <Divider />
            <MenuItem onClick={() => {
              setMenuAnchor(null);
              signOut();
            }}>
              <ListItemIcon><Logout /></ListItemIcon>
              Sign out
            </MenuItem>
          </Menu>
        </Toolbar>
      </AppBar>

      <Drawer
        variant="persistent"
        open={drawerOpen}
        sx={{
          width: drawerOpen ? drawerWidth : 0,
          flexShrink: 0,
          '& .MuiDrawer-paper': {
            top: 'var(--og-navbar-height, 64px)',
            height: 'calc(100% - var(--og-navbar-height, 64px))',
            width: drawerWidth,
            boxSizing: 'border-box',
            background: 'rgba(17, 20, 27, 0.78)',
            backdropFilter: 'saturate(160%) blur(14px)',
            WebkitBackdropFilter: 'saturate(160%) blur(14px)',
            borderRight: '1px solid rgba(255,255,255,0.08)',
          },
        }}
      >
        <List>
          {visibleItems.map((it) => (
            <ListItemButton
              key={it.path}
              selected={loc.pathname === it.path
                || (it.path !== '/tlife' && loc.pathname.startsWith(it.path))}
              onClick={() => nav(it.path)}
            >
              <ListItemIcon>{it.icon}</ListItemIcon>
              <ListItemText primary={it.label} />
            </ListItemButton>
          ))}
        </List>
      </Drawer>

      <Box
        component="main"
        sx={{
          flexGrow: 1,
          p: 3,
          ml: drawerOpen ? 0 : 0,
          transition: 'margin 0.2s',
        }}
      >
        {children}
      </Box>
    </Box>
  );
}
