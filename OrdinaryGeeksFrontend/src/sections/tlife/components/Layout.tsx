import {
  AppBar, Box, Drawer, IconButton, List, ListItemButton, ListItemIcon,
  ListItemText, Menu, MenuItem, Toolbar, Typography, Avatar, Divider,
} from '@mui/material';
import {
  Menu as MenuIcon, RestaurantMenu, FitnessCenter, MenuBook,
  Public, CloudUpload, AdminPanelSettings, Dashboard,
  Logout, AccountCircle, EventNote, ShoppingCart, Groups,
  ChurchOutlined, Psychology, GridOn,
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
  { label: 'Community', path: '/tlife/groups', icon: <Groups /> },
  { label: 'The Steeple', path: '/tlife/steeple', icon: <ChurchOutlined /> },
  { label: 'Mental Challenges', path: '/tlife/mind', icon: <Psychology /> },
  { label: 'Backup / Restore', path: '/tlife/backup', icon: <CloudUpload /> },
  { label: 'Admin: Users', path: '/tlife/admin/users',
    icon: <AdminPanelSettings />, adminOnly: true },
  { label: 'Admin: Crosswords', path: '/tlife/admin/crosswords',
    icon: <GridOn />, adminOnly: true },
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
        position="fixed"
        sx={{ zIndex: (t) => t.zIndex.drawer + 1 }}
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
          <Typography variant="h6" sx={{ flexGrow: 1, fontWeight: 600 }}>
            Transformative Life
          </Typography>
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
            width: drawerWidth,
            boxSizing: 'border-box',
          },
        }}
      >
        <Toolbar />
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
        <Toolbar />
        {children}
      </Box>
    </Box>
  );
}
